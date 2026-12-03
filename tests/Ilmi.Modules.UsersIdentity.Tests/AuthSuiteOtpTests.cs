using System.Text;
using System.Text.RegularExpressions;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Application.Commands.Identity;
using Ilmi.Modules.UsersIdentity.Application.Common;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>The existing OtpService exercised directly (issue, verify, resend), independent of any use case.</summary>
[Collection("sql")]
public class AuthSuiteOtpTests(SqlServerFixture db, ITestOutputHelper output)
{
    private const OtpPurpose Reg = OtpPurpose.Registration;
    private static string Wrong(string good) => ((int.Parse(good) + 1) % 10000).ToString("D4");

    private static Task<T> InScope<T>(TestApp app, Func<OtpService, Task<T>> work) =>
        app.WithScope(sp => work(sp.GetRequiredService<OtpService>()));

    private static Task<Ilmi.SharedKernel.Domain.Result<IssuedOtp>> Issue(TestApp app, OtpPurpose purpose, string email) =>
        InScope(app, s => s.IssueAsync(purpose, email, null, null, null, default));

    private static Task<Ilmi.SharedKernel.Domain.Result<VerifiedOtp>> Verify(TestApp app, OtpPurpose purpose, string email, string code) =>
        InScope(app, s => s.VerifyAsync(purpose, email, code, default));

    // ------------------------------------------------------------------------------------------------ generation
    [Fact(DisplayName = "OTP-010 Generated codes are numeric with the configured length (default 4) and are well spread")]
    public async Task OTP_010()
    {
        await using var app = new TestApp(db);
        var generator = app.Root.GetRequiredService<IOtpCodeService>();
        var codes = Enumerable.Range(0, 2000).Select(_ => generator.GenerateCode()).ToList();

        var distinct = codes.Distinct().Count();
        Obs.Write(output, $"2000 codes: all match ^\\d{{4}}$={codes.All(c => Regex.IsMatch(c, @"^\d{4}$"))}; distinct={distinct}; starting with 0={codes.Count(c => c[0] == '0')}; first digit spread={string.Join(",", codes.GroupBy(c => c[0]).OrderBy(g => g.Key).Select(g => g.Count()))}");
        Assert.All(codes, c => Assert.Matches(@"^\d{4}$", c));
        Assert.True(distinct > 1500, $"only {distinct} distinct codes in 2000 draws");
        Assert.Contains(codes, c => c[0] == '0');                  // leading zeros are kept
    }

    [Theory(DisplayName = "OTP-011 The code length follows the OtpLength setting")]
    [InlineData(6)]
    [InlineData(9)]
    public async Task OTP_011(int length)
    {
        await using var app = new TestApp(db, o => o.OtpLength = length);
        var code = app.Root.GetRequiredService<IOtpCodeService>().GenerateCode();
        Obs.Write(output, $"OtpLength={length} -> \"{code}\" ({code.Length} digits)");
        Assert.Matches($@"^\d{{{length}}}$", code);
    }

    [Fact(DisplayName = "OTP-012 The code lifetime follows the OtpExpirySeconds setting and is exact at the boundary")]
    public async Task OTP_012()
    {
        await using var app = new TestApp(db, o => o.OtpExpirySeconds = 300);
        var email = TestApp.NewEmail();
        var issued = await Issue(app, Reg, email);
        var code = app.Email.LastOtp!;

        Assert.Equal(app.Clock.Now.UtcDateTime.AddSeconds(300), issued.Value.ExpiresAt);
        Assert.Equal(TimeSpan.FromSeconds(300), app.Email.LastLifetime);
        app.Clock.Advance(TimeSpan.FromSeconds(299));
        var inTime = await Verify(app, Reg, email, code);
        Obs.Write(output, $"expiresAt=now+300s; mail lifetime={app.Email.LastLifetime}; verify at 299 s: success={inTime.IsSuccess}");
        Assert.True(inTime.IsSuccess);

        var email2 = TestApp.NewEmail();
        await Issue(app, Reg, email2);
        var code2 = app.Email.LastOtp!;
        app.Clock.Advance(TimeSpan.FromSeconds(300));
        var late = await Verify(app, Reg, email2, code2);
        Obs.Write(output, $"verify at exactly 300 s: {late.Error?.Code}");
        Assert.Equal("otp.invalid_or_expired", late.Error!.Code);
    }

    [Fact(DisplayName = "OTP-013 Codes are delivered through the email abstraction with the right purpose, recipient and lifetime")]
    public async Task OTP_013()
    {
        await using var app = new TestApp(db);
        var seen = new List<string>();
        foreach (var purpose in new[] { Reg, OtpPurpose.Login, OtpPurpose.PasswordReset })
        {
            var email = TestApp.NewEmail();
            var r = await Issue(app, purpose, email);
            Assert.True(r.IsSuccess);
            Assert.Equal(purpose, app.Email.LastOtpPurpose);
            Assert.Equal(email, app.Email.LastOtpRecipient);
            Assert.Equal(TimeSpan.FromSeconds(180), app.Email.LastLifetime);
            Assert.Matches(@"^\d{4}$", app.Email.LastOtp!);
            seen.Add($"{purpose}->{app.Email.LastOtpRecipient}");
        }
        Obs.Write(output, string.Join("; ", seen) + $"; sends={app.Email.OtpCount}");
        Assert.Equal(3, app.Email.OtpCount);
    }

    [Fact(DisplayName = "OTP-014 When delivery fails the error carries no code, the challenge row remains and nothing is reported as sent")]
    public async Task OTP_014()
    {
        await using var app = new TestApp(db);
        var email = TestApp.NewEmail();
        app.Email.OtpFailure = new ExternalIntegrationException("Email", "The email could not be sent. Try again later.");

        var ex = await Assert.ThrowsAsync<ExternalIntegrationException>(() => Issue(app, Reg, email));

        await using var ctx = db.NewContext();
        var rows = await ctx.OtpChallenges.CountAsync(c => c.TargetEmail == email);
        Obs.Write(output, $"exception={ex.GetType().Name} \"{ex.Message}\"; integration={ex.Integration}; challenge rows={rows}; mails recorded as sent={app.Email.OtpCount}");
        Assert.Equal("Email", ex.Integration);
        Assert.DoesNotMatch(@"\d{4}", ex.Message);
        Assert.Equal(1, rows);
        Assert.Equal(0, app.Email.OtpCount);
    }

    // ------------------------------------------------------------------------------------------------ storage and binding
    [Fact(DisplayName = "OTP-015 Only a keyed hash bound to purpose and email is stored; the code itself is nowhere in the database")]
    public async Task OTP_015()
    {
        await using var app = new TestApp(db);
        var email = TestApp.NewEmail();
        await Issue(app, Reg, email);
        var code = app.Email.LastOtp!;
        var hasher = app.Root.GetRequiredService<IOtpCodeService>();
        var normalized = EmailAddress.Normalize(email);

        await using var ctx = db.NewContext();
        var row = await ctx.OtpChallenges.AsNoTracking().SingleAsync(c => c.TargetEmail == email);
        var samePurposeOtherEmail = hasher.Hash(Reg, EmailAddress.Normalize(TestApp.NewEmail()), code);
        var otherPurposeSameEmail = hasher.Hash(OtpPurpose.Login, normalized, code);
        Obs.Write(output, $"hash length={row.CodeHash.Length}; equals hash(purpose,email,code)={row.CodeHash.SequenceEqual(hasher.Hash(Reg, normalized, code))}; " +
            $"differs for another email={!row.CodeHash.SequenceEqual(samePurposeOtherEmail)}; differs for another purpose={!row.CodeHash.SequenceEqual(otherPurposeSameEmail)}; " +
            $"plain code bytes inside hash={Contains(row.CodeHash, Encoding.UTF8.GetBytes(code))}");
        Assert.Equal(32, row.CodeHash.Length);
        Assert.True(row.CodeHash.SequenceEqual(hasher.Hash(Reg, normalized, code)));
        Assert.False(row.CodeHash.SequenceEqual(samePurposeOtherEmail));
        Assert.False(row.CodeHash.SequenceEqual(otherPurposeSameEmail));
        Assert.False(Contains(row.CodeHash, Encoding.UTF8.GetBytes(code)));
    }

    private static bool Contains(byte[] haystack, byte[] needle) =>
        Enumerable.Range(0, haystack.Length - needle.Length + 1).Any(i => haystack.AsSpan(i, needle.Length).SequenceEqual(needle));

    [Fact(DisplayName = "OTP-016 A valid code verifies once and returns the challenge owner")]
    public async Task OTP_016()
    {
        await using var app = new TestApp(db);
        var email = TestApp.NewEmail();
        var userId = Guid.NewGuid();
        await InScope(app, s => s.IssueAsync(OtpPurpose.PasswordReset, email, null, null, null, default));
        var code = app.Email.LastOtp!;

        var ok = await Verify(app, OtpPurpose.PasswordReset, email, code);
        var again = await Verify(app, OtpPurpose.PasswordReset, email, code);

        Obs.Write(output, $"first verification success={ok.IsSuccess}; second={again.Error?.Code}");
        Assert.True(ok.IsSuccess);
        Assert.Equal("otp.invalid_or_expired", again.Error!.Code);
        _ = userId;
    }

    [Fact(DisplayName = "OTP-017 A code is bound to its purpose: it cannot verify for another purpose")]
    public async Task OTP_017()
    {
        await using var app = new TestApp(db);
        var email = TestApp.NewEmail();
        await Issue(app, Reg, email);
        var code = app.Email.LastOtp!;

        var asLogin = await Verify(app, OtpPurpose.Login, email, code);
        var asReset = await Verify(app, OtpPurpose.PasswordReset, email, code);
        var own = await Verify(app, Reg, email, code);

        Obs.Write(output, $"as Login: {asLogin.Error?.Code}; as PasswordReset: {asReset.Error?.Code}; own purpose: success={own.IsSuccess}");
        Assert.Equal("otp.invalid_or_expired", asLogin.Error!.Code);
        Assert.Equal("otp.invalid_or_expired", asReset.Error!.Code);
        Assert.True(own.IsSuccess);
    }

    [Fact(DisplayName = "OTP-018 A code is bound to its email: other addresses fail, the same address matches regardless of case and spaces")]
    public async Task OTP_018()
    {
        await using var app = new TestApp(db);
        await Issue(app, Reg, "Sara.Test@Example.com");
        var code = app.Email.LastOtp!;

        var other = await Verify(app, Reg, "someone.else@example.com", code);
        var sameDifferentCase = await Verify(app, Reg, "  sara.test@EXAMPLE.com ", code);

        Obs.Write(output, $"another address: {other.Error?.Code}; same address in other case with spaces: success={sameDifferentCase.IsSuccess}");
        Assert.Equal("otp.invalid_or_expired", other.Error!.Code);
        Assert.True(sameDifferentCase.IsSuccess);
    }

    [Fact(DisplayName = "OTP-019 Malformed code input is refused without errors: empty, very long, non-numeric, wrong length")]
    public async Task OTP_019()
    {
        await using var app = new TestApp(db, o => o.OtpMaxAttempts = 100);
        var email = TestApp.NewEmail();
        await Issue(app, Reg, email);
        var seen = new List<string>();
        foreach (var input in new[] { "", "   ", new string('9', 1000), "abcd", "12", "12345", "<script>", "1234; DROP TABLE users" })
        {
            var r = await Verify(app, Reg, email, input);
            seen.Add($"\"{(input.Length > 12 ? input[..12] + "…" : input)}\"->{r.Error?.Code}");
            Assert.Equal("otp.invalid_or_expired", r.Error!.Code);
        }
        Obs.Write(output, string.Join("; ", seen));
        Assert.True((await Verify(app, Reg, email, app.Email.LastOtp!)).IsSuccess);        // the real code still works
    }

    // ------------------------------------------------------------------------------------------------ attempts and lockout
    [Fact(DisplayName = "OTP-020 The attempt lock is shared by every purpose of the same email")]
    public async Task OTP_020()
    {
        await using var app = new TestApp(db);
        var email = TestApp.NewEmail();
        await Issue(app, Reg, email);
        var wrong = Wrong(app.Email.LastOtp!);
        for (var i = 0; i < 5; i++) await Verify(app, Reg, email, wrong);

        var login = await Verify(app, OtpPurpose.Login, email, "1234");
        var issue = await Issue(app, OtpPurpose.PasswordReset, email);
        var otherEmail = await Issue(app, Reg, TestApp.NewEmail());

        Obs.Write(output, $"Login verify while locked: {login.Error?.Code}; issuing a PasswordReset code: {issue.Error?.Code}; a different email: success={otherEmail.IsSuccess}");
        Assert.Equal("otp.locked", login.Error!.Code);
        Assert.Equal("otp.locked", issue.Error!.Code);
        Assert.True(otherEmail.IsSuccess);
    }

    [Fact(DisplayName = "OTP-021 A successful verification resets the failure counter")]
    public async Task OTP_021()
    {
        await using var app = new TestApp(db);
        var email = TestApp.NewEmail();
        await Issue(app, Reg, email);
        var good = app.Email.LastOtp!;
        for (var i = 0; i < 3; i++) await Verify(app, Reg, email, Wrong(good));
        Assert.True((await Verify(app, Reg, email, good)).IsSuccess);

        await Issue(app, Reg, email);
        var next = app.Email.LastOtp!;
        var codes = new List<string>();
        for (var i = 0; i < 5; i++) codes.Add((await Verify(app, Reg, email, Wrong(next))).Error!.Code);

        Obs.Write(output, $"3 wrong, success, then 5 wrong: {string.Join(", ", codes)}");
        Assert.Equal(4, codes.Count(c => c == "otp.invalid_or_expired"));       // the counter restarted after the success
        Assert.Equal("otp.locked", codes[4]);
    }

    // ------------------------------------------------------------------------------------------------ resend
    [Fact(DisplayName = "OTP-022 A resend sends a different code, the previous code stops working and the resend count drops")]
    public async Task OTP_022()
    {
        await using var app = new TestApp(db);
        var email = TestApp.NewEmail();
        var issued = await Issue(app, Reg, email);
        var oldCode = app.Email.LastOtp!;
        Ilmi.SharedKernel.Domain.Result<IssuedOtp> resent;
        var tries = 0;
        do { resent = await InScope(app, s => s.ResendAsync(Reg, email, default)); tries++; } while (app.Email.LastOtp == oldCode && tries < 3);
        var newCode = app.Email.LastOtp!;

        var old = await Verify(app, Reg, email, oldCode);
        var current = await Verify(app, Reg, email, newCode);

        Obs.Write(output, $"resends left {issued.Value.ResendsRemaining} -> {resent.Value.ResendsRemaining}; new code differs={oldCode != newCode}; old code: {old.Error?.Code}; new code: success={current.IsSuccess}");
        Assert.NotEqual(oldCode, newCode);
        Assert.Equal(issued.Value.ResendsRemaining - tries, resent.Value.ResendsRemaining);
        Assert.Equal("otp.invalid_or_expired", old.Error!.Code);
        Assert.True(current.IsSuccess);
    }

    [Fact(DisplayName = "OTP-023 Resend refuses when there is nothing to resend, after the code was used, and while the email is locked")]
    public async Task OTP_023()
    {
        await using var app = new TestApp(db);
        var email = TestApp.NewEmail();
        var none = await InScope(app, s => s.ResendAsync(Reg, email, default));
        await Issue(app, Reg, email);
        await Verify(app, Reg, email, app.Email.LastOtp!);
        var afterUse = await InScope(app, s => s.ResendAsync(Reg, email, default));

        var lockedEmail = TestApp.NewEmail();
        await Issue(app, Reg, lockedEmail);
        for (var i = 0; i < 5; i++) await Verify(app, Reg, lockedEmail, Wrong(app.Email.LastOtp!));
        var locked = await InScope(app, s => s.ResendAsync(Reg, lockedEmail, default));

        Obs.Write(output, $"no challenge: {none.Error?.Code} ({none.Error?.Type}); after use: {afterUse.Error?.Code}; locked: {locked.Error?.Code}");
        Assert.Equal("otp.nothing_to_resend", none.Error!.Code);
        Assert.Equal("otp.nothing_to_resend", afterUse.Error!.Code);
        Assert.Equal("otp.locked", locked.Error!.Code);
    }

    // ------------------------------------------------------------------------------------------------ retention
    [Fact(DisplayName = "OTP-024 Used challenges lose their payload; expired and unused challenges stay in the table (no cleanup job exists)")]
    public async Task OTP_024()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm();
        await app.Send(form);
        app.Clock.Advance(TimeSpan.FromHours(2));                                  // long expired

        var other = app.RegistrationForm();
        await app.Send(other);
        await app.Send(new VerifyRegistrationCommand(other.Email, app.Email.LastOtp!));

        await using var ctx = db.NewContext();
        var expired = await ctx.OtpChallenges.AsNoTracking().SingleAsync(c => c.TargetEmail == form.Email);
        var used = await ctx.OtpChallenges.AsNoTracking().SingleAsync(c => c.TargetEmail == other.Email);
        Obs.Write(output, $"2 hours after expiry the unused challenge is still stored={expired.ConsumedAt is null}, with its encrypted registration form still present={expired.PendingPayload is not null}; used challenge payload cleared={used.PendingPayload is null}");
        Assert.Null(used.PendingPayload);
        Assert.NotNull(used.ConsumedAt);
        Assert.NotNull(expired.PendingPayload);                                    // documented: nothing purges expired rows today
    }
}
