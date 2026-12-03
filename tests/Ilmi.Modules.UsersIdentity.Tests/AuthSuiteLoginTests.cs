using System.Text.Json;
using System.Text.RegularExpressions;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Application.Commands.Identity;
using Ilmi.Modules.UsersIdentity.Application.Commands.Users;
using Ilmi.Modules.UsersIdentity.Application.Common;
using Ilmi.Modules.UsersIdentity.Application.Services;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>Login (password, then emailed code) through the real handlers and database. Each test starts from a fresh registered user.</summary>
[Collection("sql")]
public class AuthSuiteLoginTests(SqlServerFixture db, ITestOutputHelper output)
{
    private static string Wrong(string good) => ((int.Parse(good) + 1) % 10000).ToString("D4");
    private const string WrongPassword = "Definitely-wrong-1";

    private async Task<int> AuditCount(LoginOutcome outcome)
    {
        await using var ctx = db.NewContext();
        return await ctx.LoginAudits.CountAsync(a => a.Outcome == outcome);
    }

    [Fact(DisplayName = "LOG-010 Login with an unregistered email is refused with the generic credentials error and sends nothing")]
    public async Task LOG_010()
    {
        await using var app = new TestApp(db);
        var email = TestApp.NewEmail();
        var before = await AuditCount(LoginOutcome.InvalidCredentials);

        var r = await app.Send(new LoginWithPasswordCommand(email, "Some-password-123"));

        Obs.Write(output, $"error={r.Error?.Code} type={r.Error?.Type}; emails sent={app.Email.OtpCount}");
        Assert.Equal("auth.invalid_credentials", r.Error!.Code);
        Assert.Equal(0, app.Email.OtpCount);
        await using var ctx = db.NewContext();
        Assert.Equal(0, await ctx.OtpChallenges.CountAsync(c => c.TargetEmail == email));
        Assert.Equal(before + 1, await AuditCount(LoginOutcome.InvalidCredentials));       // the failure is audited
    }

    [Fact(DisplayName = "LOG-011 Login with a wrong password gives the same answer as an unknown email and sends no code")]
    public async Task LOG_011()
    {
        await using var app = new TestApp(db);
        var (_, email, _) = await app.RegisterAsync();
        var sentBefore = app.Email.OtpCount;
        var unknown = await app.Send(new LoginWithPasswordCommand(TestApp.NewEmail(), WrongPassword));

        var wrong = await app.Send(new LoginWithPasswordCommand(email, WrongPassword));

        Obs.Write(output, $"wrong password: {wrong.Error?.Code} / unknown email: {unknown.Error?.Code}; same error object={Equals(wrong.Error, unknown.Error)}; extra emails={app.Email.OtpCount - sentBefore}");
        Assert.Equal(unknown.Error, wrong.Error);
        Assert.Equal(sentBefore, app.Email.OtpCount);
    }

    [Fact(DisplayName = "LOG-012 Login with valid credentials emails a 4-digit code to the account address and returns only the expiry and resends left")]
    public async Task LOG_012()
    {
        await using var app = new TestApp(db);
        var (_, email, password) = await app.RegisterAsync();

        var r = await app.Send(new LoginWithPasswordCommand(email, password));

        Assert.True(r.IsSuccess, r.Error?.Message);
        var json = JsonSerializer.Serialize(r.Value);
        Obs.Write(output, $"response={json}; purpose={app.Email.LastOtpPurpose}; recipient matches={string.Equals(app.Email.LastOtpRecipient, email, StringComparison.OrdinalIgnoreCase)}; lifetime={app.Email.LastLifetime}");
        Assert.Equal(app.Clock.Now.UtcDateTime.AddSeconds(180), r.Value.ExpiresAt);
        Assert.Equal(3, r.Value.ResendsRemaining);
        Assert.Equal(OtpPurpose.Login, app.Email.LastOtpPurpose);
        Assert.Matches(@"^\d{4}$", app.Email.LastOtp!);
        Assert.Equal(email, app.Email.LastOtpRecipient, ignoreCase: true);
        Assert.DoesNotContain(app.Email.LastOtp!, json);
        Assert.DoesNotContain(password, json);
    }

    [Fact(DisplayName = "LOG-013 The fifth wrong password locks the account and a correct password is then refused without sending a code")]
    public async Task LOG_013()
    {
        await using var app = new TestApp(db);
        var (_, email, password) = await app.RegisterAsync();
        var sent = app.Email.OtpCount;
        var codes = new List<string>();
        for (var i = 0; i < 5; i++) codes.Add((await app.Send(new LoginWithPasswordCommand(email, WrongPassword))).Error!.Code);
        var correct = await app.Send(new LoginWithPasswordCommand(email, password));

        Obs.Write(output, $"attempts 1-5: {string.Join(", ", codes)}; correct password afterwards: {correct.Error?.Code} ({correct.Error?.Type}); emails sent={app.Email.OtpCount - sent}");
        Assert.Equal(["auth.invalid_credentials", "auth.invalid_credentials", "auth.invalid_credentials", "auth.invalid_credentials", "auth.account_locked"], codes);
        Assert.Equal("auth.account_locked", correct.Error!.Code);
        Assert.Equal(sent, app.Email.OtpCount);
    }

    [Fact(DisplayName = "LOG-014 A successful password step resets the failed-password counter")]
    public async Task LOG_014()
    {
        await using var app = new TestApp(db);
        var (_, email, password) = await app.RegisterAsync();
        for (var i = 0; i < 4; i++) await app.Send(new LoginWithPasswordCommand(email, WrongPassword));
        Assert.True((await app.Send(new LoginWithPasswordCommand(email, password))).IsSuccess);       // counter back to zero

        var codes = new List<string>();
        for (var i = 0; i < 5; i++) codes.Add((await app.Send(new LoginWithPasswordCommand(email, WrongPassword))).Error!.Code);

        Obs.Write(output, $"after the reset: {string.Join(", ", codes)}");
        Assert.Equal(4, codes.Count(c => c == "auth.invalid_credentials"));     // four more failures do not lock; the fifth does
        Assert.Equal("auth.account_locked", codes[4]);
    }

    [Fact(DisplayName = "LOG-015 A deactivated account with the correct password is refused as inactive and gets no code; a wrong password still gets the generic error")]
    public async Task LOG_015()
    {
        await using var app = new TestApp(db);
        var (userId, email, password) = await app.RegisterAsync();
        Assert.True((await app.Send(new DeactivateAccountCommand(userId))).IsSuccess);
        var sent = app.Email.OtpCount;

        var correct = await app.Send(new LoginWithPasswordCommand(email, password));
        var wrong = await app.Send(new LoginWithPasswordCommand(email, WrongPassword));

        Obs.Write(output, $"correct password: {correct.Error?.Code} ({correct.Error?.Type}); wrong password: {wrong.Error?.Code}; emails sent={app.Email.OtpCount - sent}");
        Assert.Equal("auth.account_inactive", correct.Error!.Code);
        Assert.Equal("auth.invalid_credentials", wrong.Error!.Code);          // the status is not revealed to someone who does not know the password
        Assert.Equal(sent, app.Email.OtpCount);
    }

    [Fact(DisplayName = "LOG-016 Login audit rows never store the full email address")]
    public async Task LOG_016()
    {
        await using var app = new TestApp(db);
        var (_, email, _) = await app.RegisterAsync();
        await app.Send(new LoginWithPasswordCommand(email, WrongPassword));

        await using var ctx = db.NewContext();
        var masked = await ctx.LoginAudits.AsNoTracking().Where(a => a.EmailMasked != null).Select(a => a.EmailMasked!).ToListAsync();
        Obs.Write(output, $"{masked.Count} audit rows with an email, e.g. \"{masked.FirstOrDefault()}\"; any equal to a full address: {masked.Any(m => string.Equals(m, email, StringComparison.OrdinalIgnoreCase))}");
        Assert.DoesNotContain(masked, m => string.Equals(m, email, StringComparison.OrdinalIgnoreCase));
    }

    // ------------------------------------------------------------------------------------------------ step 2: the code
    [Fact(DisplayName = "LOG-020 A valid login code returns a one-year session whose token is not stored in the database")]
    public async Task LOG_020()
    {
        await using var app = new TestApp(db);
        var (userId, email, password) = await app.RegisterAsync();
        await app.Send(new LoginWithPasswordCommand(email, password));

        var r = await app.Send(new VerifyLoginOtpCommand(email, app.Email.LastOtp!, ClientType.Web, null));

        Assert.True(r.IsSuccess, r.Error?.Message);
        var session = r.Value;
        Obs.Write(output, $"token length={session.Token.Length}; lifetime={(session.ExpiresAt - session.IssuedAt).TotalDays} days; user matches={session.UserId == userId}");
        Assert.Equal(userId, session.UserId);
        Assert.True(session.Token.Length >= 32);
        Assert.Equal(TimeSpan.FromDays(365), session.ExpiresAt - session.IssuedAt);
        await using var scope = app.Root.CreateAsyncScope();
        Assert.NotNull(await scope.ServiceProvider.GetRequiredService<ISessionAuthenticator>().AuthenticateAsync(session.Token, default));
        await using var ctx = db.NewContext();
        var row = await ctx.UserSessions.AsNoTracking().SingleAsync(s => s.Id == session.SessionId);
        Assert.Equal(32, row.RefreshTokenHash.Length);                            // only a hash is stored
        Assert.NotEqual(System.Text.Encoding.UTF8.GetBytes(session.Token), row.RefreshTokenHash);
        Assert.True(await ctx.LoginAudits.AnyAsync(a => a.UserId == userId && a.Outcome == LoginOutcome.Success));
    }

    [Fact(DisplayName = "LOG-021 A wrong login code is refused, creates no session and is audited")]
    public async Task LOG_021()
    {
        await using var app = new TestApp(db);
        var (userId, email, password) = await app.RegisterAsync();
        await app.Send(new LoginWithPasswordCommand(email, password));
        var before = await AuditCount(LoginOutcome.InvalidOtp);

        var r = await app.Send(new VerifyLoginOtpCommand(email, Wrong(app.Email.LastOtp!), ClientType.Web, null));

        Obs.Write(output, $"error={r.Error?.Code} type={r.Error?.Type}");
        Assert.Equal("otp.invalid_or_expired", r.Error!.Code);
        await using var ctx = db.NewContext();
        Assert.Equal(0, await ctx.UserSessions.CountAsync(s => s.UserId == userId));
        Assert.Equal(before + 1, await AuditCount(LoginOutcome.InvalidOtp));
    }

    [Fact(DisplayName = "LOG-022 An expired login code is refused (valid at 179 seconds, expired at 180)")]
    public async Task LOG_022()
    {
        await using var app = new TestApp(db);
        var (_, email, password) = await app.RegisterAsync();
        await app.Send(new LoginWithPasswordCommand(email, password));
        var code = app.Email.LastOtp!;

        app.Clock.Advance(TimeSpan.FromSeconds(180));
        var expired = await app.Send(new VerifyLoginOtpCommand(email, code, ClientType.Web, null));

        Obs.Write(output, $"at 180 s: {expired.Error?.Code}");
        Assert.Equal("otp.invalid_or_expired", expired.Error!.Code);

        // The same boundary one second earlier succeeds (a separate login, so the first code is not consumed by the failure above).
        await using var app2 = new TestApp(db);
        var (_, email2, password2) = await app2.RegisterAsync();
        await app2.Send(new LoginWithPasswordCommand(email2, password2));
        app2.Clock.Advance(TimeSpan.FromSeconds(179));
        var inTime = await app2.Send(new VerifyLoginOtpCommand(email2, app2.Email.LastOtp!, ClientType.Web, null));
        Obs.Write(output, $"at 179 s: success={inTime.IsSuccess}");
        Assert.True(inTime.IsSuccess);
    }

    [Fact(DisplayName = "LOG-023 A login code cannot be used twice and creates exactly one session")]
    public async Task LOG_023()
    {
        await using var app = new TestApp(db);
        var (userId, email, password) = await app.RegisterAsync();
        await app.Send(new LoginWithPasswordCommand(email, password));
        var code = app.Email.LastOtp!;

        var first = await app.Send(new VerifyLoginOtpCommand(email, code, ClientType.Web, null));
        var replay = await app.Send(new VerifyLoginOtpCommand(email, code, ClientType.Web, null));

        Obs.Write(output, $"first success={first.IsSuccess}; replay={replay.Error?.Code}");
        Assert.True(first.IsSuccess);
        Assert.Equal("otp.invalid_or_expired", replay.Error!.Code);
        await using var ctx = db.NewContext();
        Assert.Equal(1, await ctx.UserSessions.CountAsync(s => s.UserId == userId));
    }

    [Fact(DisplayName = "LOG-024 A code issued to one user cannot log in another user")]
    public async Task LOG_024()
    {
        await using var app = new TestApp(db);
        var (_, emailA, passwordA) = await app.RegisterAsync();
        var (_, emailB, passwordB) = await app.RegisterAsync();
        await app.Send(new LoginWithPasswordCommand(emailA, passwordA));
        var codeA = app.Email.LastOtp!;
        await app.Send(new LoginWithPasswordCommand(emailB, passwordB));
        var codeB = app.Email.LastOtp!;
        if (codeA == codeB) { app.Clock.Advance(TimeSpan.FromSeconds(1)); await app.Send(new LoginWithPasswordCommand(emailB, passwordB)); codeB = app.Email.LastOtp!; }

        var crossed = await app.Send(new VerifyLoginOtpCommand(emailB, codeA, ClientType.Web, null));
        var own = await app.Send(new VerifyLoginOtpCommand(emailA, codeA, ClientType.Web, null));

        Obs.Write(output, $"A's code on B's email: {crossed.Error?.Code}; A's code on A's email: success={own.IsSuccess}");
        Assert.True(codeA != codeB || crossed.IsFailure);
        if (codeA != codeB) Assert.Equal("otp.invalid_or_expired", crossed.Error!.Code);
        Assert.True(own.IsSuccess);
    }

    [Fact(DisplayName = "LOG-025 A registration or password-reset code cannot be used to log in")]
    public async Task LOG_025()
    {
        await using var app = new TestApp(db);
        var (_, email, _) = await app.RegisterAsync();                      // no Login challenge exists yet
        Assert.True((await app.Send(new RequestPasswordResetCommand(email))).IsSuccess);
        var resetCode = app.Email.LastOtp!;
        var viaReset = await app.Send(new VerifyLoginOtpCommand(email, resetCode, ClientType.Web, null));

        var registrationCode = await app.WithScope(async sp =>
        {
            await sp.GetRequiredService<OtpService>().IssueAsync(OtpPurpose.Registration, email, null, null, null, default);
            return app.Email.LastOtp!;
        });
        var viaRegistration = await app.Send(new VerifyLoginOtpCommand(email, registrationCode, ClientType.Web, null));

        Obs.Write(output, $"password-reset code: {viaReset.Error?.Code}; registration code: {viaRegistration.Error?.Code}");
        Assert.Equal("otp.invalid_or_expired", viaReset.Error!.Code);
        Assert.Equal("otp.invalid_or_expired", viaRegistration.Error!.Code);
    }

    [Fact(DisplayName = "LOG-026 A login code for an unknown email gets the same answer as a wrong code")]
    public async Task LOG_026()
    {
        await using var app = new TestApp(db);
        var (_, email, password) = await app.RegisterAsync();
        await app.Send(new LoginWithPasswordCommand(email, password));
        var wrong = await app.Send(new VerifyLoginOtpCommand(email, Wrong(app.Email.LastOtp!), ClientType.Web, null));

        var unknown = await app.Send(new VerifyLoginOtpCommand(TestApp.NewEmail(), "1234", ClientType.Web, null));

        Obs.Write(output, $"unknown email: {unknown.Error?.Code}; wrong code: {wrong.Error?.Code}");
        Assert.Equal(wrong.Error, unknown.Error);
    }

    [Fact(DisplayName = "LOG-027 Login code input: empty is a validation error, non-numeric is refused, surrounding spaces are trimmed")]
    public async Task LOG_027()
    {
        await using var app = new TestApp(db);
        var (_, email, password) = await app.RegisterAsync();
        await app.Send(new LoginWithPasswordCommand(email, password));
        var code = app.Email.LastOtp!;

        var empty = await app.Send(new VerifyLoginOtpCommand(email, "", ClientType.Web, null));
        var letters = await app.Send(new VerifyLoginOtpCommand(email, "abcd", ClientType.Web, null));
        var padded = await app.Send(new VerifyLoginOtpCommand(email, $"  {code}  ", ClientType.Web, null));

        Obs.Write(output, $"empty: {empty.Error?.Code}; letters: {letters.Error?.Code}; padded correct code: success={padded.IsSuccess}");
        Assert.Equal("validation.failed", empty.Error!.Code);
        Assert.Equal("otp.invalid_or_expired", letters.Error!.Code);
        Assert.True(padded.IsSuccess);
    }

    [Fact(DisplayName = "LOG-028 An account deactivated between the password step and the code step gets no session")]
    public async Task LOG_028()
    {
        await using var app = new TestApp(db);
        var (userId, email, password) = await app.RegisterAsync();
        await app.Send(new LoginWithPasswordCommand(email, password));
        Assert.True((await app.Send(new DeactivateAccountCommand(userId))).IsSuccess);

        var r = await app.Send(new VerifyLoginOtpCommand(email, app.Email.LastOtp!, ClientType.Web, null));

        Obs.Write(output, $"error={r.Error?.Code}");
        Assert.Equal("auth.account_inactive", r.Error!.Code);
        await using var ctx = db.NewContext();
        Assert.Equal(0, await ctx.UserSessions.CountAsync(s => s.UserId == userId));
    }

    [Fact(DisplayName = "LOG-029 Five wrong login codes lock verification; even the correct code and a new password login are then refused")]
    public async Task LOG_029()
    {
        await using var app = new TestApp(db);
        var (_, email, password) = await app.RegisterAsync();
        await app.Send(new LoginWithPasswordCommand(email, password));
        var good = app.Email.LastOtp!;
        var wrong = Wrong(good);
        var codes = new List<string>();
        for (var i = 0; i < 5; i++) codes.Add((await app.Send(new VerifyLoginOtpCommand(email, wrong, ClientType.Web, null))).Error!.Code);
        var sent = app.Email.OtpCount;

        var correct = await app.Send(new VerifyLoginOtpCommand(email, good, ClientType.Web, null));
        var relogin = await app.Send(new LoginWithPasswordCommand(email, password));

        Obs.Write(output, $"attempts: {string.Join(", ", codes)}; correct code: {correct.Error?.Code}; new password login: {relogin.Error?.Code} ({relogin.Error?.Type}); emails sent={app.Email.OtpCount - sent}");
        Assert.Equal(["otp.invalid_or_expired", "otp.invalid_or_expired", "otp.invalid_or_expired", "otp.invalid_or_expired", "otp.locked"], codes);
        Assert.Equal("otp.locked", correct.Error!.Code);
        Assert.Equal("otp.locked", relogin.Error!.Code);
        Assert.Equal(sent, app.Email.OtpCount);
        app.Clock.Advance(TimeSpan.FromMinutes(10).Add(TimeSpan.FromSeconds(1)));
        Assert.True((await app.Send(new LoginWithPasswordCommand(email, password))).IsSuccess);
    }

    [Fact(DisplayName = "LOG-030 After the OTP lock expires the user can log in again with a new code")]
    public async Task LOG_030()
    {
        await using var app = new TestApp(db);
        var (_, email, password) = await app.RegisterAsync();
        await app.Send(new LoginWithPasswordCommand(email, password));
        for (var i = 0; i < 5; i++) await app.Send(new VerifyLoginOtpCommand(email, Wrong(app.Email.LastOtp!), ClientType.Web, null));
        app.Clock.Advance(TimeSpan.FromMinutes(10).Add(TimeSpan.FromSeconds(1)));

        Assert.True((await app.Send(new LoginWithPasswordCommand(email, password))).IsSuccess);
        var session = await app.Send(new VerifyLoginOtpCommand(email, app.Email.LastOtp!, ClientType.Web, null));

        Obs.Write(output, $"session after the lock expired: success={session.IsSuccess}");
        Assert.True(session.IsSuccess);
    }
}
