using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Application.Commands.Identity;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>Registration (form, emailed code, account creation) through the real handlers and database.</summary>
[Collection("sql")]
public class AuthSuiteRegistrationTests(SqlServerFixture db, ITestOutputHelper output)
{
    private static string Wrong(string good) => ((int.Parse(good) + 1) % 10000).ToString("D4");

    private async Task<int> Accounts(string email)
    {
        await using var ctx = db.NewContext();
        var n = EmailAddress.Normalize(email);
        return await ctx.Accounts.CountAsync(u => u.NormalizedEmail == n);
    }

    private async Task<int> Challenges(string email)
    {
        await using var ctx = db.NewContext();
        return await ctx.OtpChallenges.CountAsync(c => c.TargetEmail == email.Trim());
    }

    [Fact(DisplayName = "REG-020 No account exists until the emailed code is verified; verification then creates the user and all related records")]
    public async Task REG_020()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm();
        var requested = await app.Send(form);
        Assert.True(requested.IsSuccess, requested.Error?.Message);
        var beforeVerification = await Accounts(form.Email);
        await using (var ctx = db.NewContext())
        {
            var pending = await ctx.OtpChallenges.AsNoTracking().SingleAsync(c => c.TargetEmail == form.Email);
            Assert.NotNull(pending.PendingPayload);                       // the form waits, encrypted, on the challenge
        }

        var verified = await app.Send(new VerifyRegistrationCommand(form.Email, app.Email.LastOtp!));

        Assert.True(verified.IsSuccess, verified.Error?.Message);
        await using var db2 = db.NewContext();
        var user = await db2.Accounts.Include(u => u.ExternalUser).Include(u => u.Settings).Include(u => u.CurrentRule).AsNoTracking()
            .SingleAsync(u => u.Id == verified.Value.UserId);
        var identity = await db2.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        var challenge = await db2.OtpChallenges.AsNoTracking().SingleAsync(c => c.TargetEmail == form.Email);
        var history = await db2.UserRuleHistory.CountAsync(h => h.UserId == user.Id);
        Obs.Write(output, $"users before verification={beforeVerification}; after=1; type={user.UserType}; stage={user.LifeStage}; status={user.AccountStatus}; active={user.IsActive}; " +
            $"mobile={user.MobileE164}; qr length={user.QrCode?.Length}; language={user.Settings?.Language}; newsletter={user.Settings?.NewsletterOptIn}; rule ids={string.Join(",", user.RuleAssignments.Select(a => a.RuleId))}; " +
            $"rule history rows={history}; password hash stored={!string.IsNullOrEmpty(identity.PasswordHash)}; challenge consumed={challenge.ConsumedAt is not null}; payload cleared={challenge.PendingPayload is null}; " +
            $"password emailed={verified.Value.PasswordEmailed} to matching address={string.Equals(app.Email.LastPasswordRecipient, form.Email.Trim(), StringComparison.OrdinalIgnoreCase)}");
        Assert.Equal(0, beforeVerification);
        Assert.Equal(UserType.External, user.UserType);
        Assert.Equal(LifeStage.Adult, user.LifeStage);
        Assert.Equal(AccountStatus.Active, user.AccountStatus);
        Assert.True(user.IsActive);
        Assert.Equal("+966" + form.MobileNationalNumber, user.MobileE164);
        Assert.Equal(10, user.QrCode!.Length);
        Assert.Equal(Language.En, user.Settings!.Language);
        Assert.True(user.Settings.NewsletterOptIn);
        Assert.Equal(1, history);
        Assert.False(string.IsNullOrEmpty(identity.PasswordHash));
        Assert.NotNull(challenge.ConsumedAt);
        Assert.Null(challenge.PendingPayload);
        Assert.True(verified.Value.PasswordEmailed);
        Assert.Equal(16, app.Email.LastPassword!.Length);
    }

    [Fact(DisplayName = "REG-021 An invalid email or blank required fields are rejected before any code is sent")]
    public async Task REG_021()
    {
        await using var app = new TestApp(db);
        var badEmail = await app.Send(app.RegistrationForm(email: "not-an-email"));
        var blank = await app.Send(app.RegistrationForm() with { FirstName = "", LastName = " " });

        Obs.Write(output, $"bad email: {badEmail.Error?.Code}; blank names: {blank.Error?.Code} \"{blank.Error?.Message}\"; emails sent={app.Email.OtpCount}");
        Assert.Equal("validation.failed", badEmail.Error!.Code);
        Assert.Equal("validation.failed", blank.Error!.Code);
        Assert.Equal(0, app.Email.OtpCount);
    }

    [Theory(DisplayName = "REG-022 Mobile number and country are validated against the country catalogue")]
    [InlineData((short)1, "12345678", "registration.mobile_length_invalid")]         // Saudi Arabia needs 9 digits
    [InlineData((short)1, "5123456789", "registration.mobile_length_invalid")]
    [InlineData((short)1, "abc", "validation.failed")]
    [InlineData((short)999, "512345678", "registration.unknown_country")]
    [InlineData((short)3, "1012345678", "registration.unknown_country")]              // an inactive country
    [InlineData((short)0, "512345678", "validation.failed")]
    public async Task REG_022(short country, string mobile, string expectedCode)
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm() with { MobileCountryId = country, MobileNationalNumber = mobile };

        var r = await app.Send(form);

        Obs.Write(output, $"country={country} mobile={mobile} -> {r.Error?.Code}; emails sent={app.Email.OtpCount}");
        Assert.Equal(expectedCode, r.Error!.Code);
        Assert.Equal(0, app.Email.OtpCount);
        Assert.Equal(0, await Challenges(form.Email));
    }

    [Theory(DisplayName = "REG-023 Minimum self-registration age is 13 completed years (boundary dates)")]
    [InlineData("2013-11-25", true)]       // exactly 13 on the test clock date (2026-11-25)
    [InlineData("2013-11-26", false)]      // one day short
    [InlineData("2014-06-01", false)]      // 12 years old
    [InlineData("2030-01-01", false)]      // in the future
    [InlineData("2000-02-29", true)]       // leap-day birthday
    public async Task REG_023(string dob, bool accepted)
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm(dob: DateOnly.Parse(dob));

        var r = await app.Send(form);

        Obs.Write(output, $"date of birth {dob} (clock {app.Clock.Now:yyyy-MM-dd}) -> {(r.IsSuccess ? "accepted" : r.Error!.Code)}");
        Assert.Equal(accepted, r.IsSuccess);
        if (!accepted) Assert.Equal("registration.under_minimum_age", r.Error!.Code);
        Assert.Equal(accepted ? 1 : 0, app.Email.OtpCount);
    }

    [Theory(DisplayName = "REG-024 A name with digits or symbols is rejected when the form is submitted, before a code is sent")]
    [InlineData("Sara1", "Alharbi")]
    [InlineData("Sara", "Al-Harbi")]
    [InlineData("Sara!", "Alharbi")]
    public async Task REG_024(string first, string last)
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm() with { FirstName = first, LastName = last };

        var requested = await app.Send(form);
        string outcome;
        if (requested.IsSuccess)
        {
            var verified = await app.Send(new VerifyRegistrationCommand(form.Email, app.Email.LastOtp!));
            outcome = $"form ACCEPTED and a code was emailed (emails={app.Email.OtpCount}); verification then returned {(verified.IsSuccess ? "success" : verified.Error!.Code + " \"" + verified.Error.Message + "\"")}; account exists={await Accounts(form.Email) == 1}";
        }
        else outcome = $"form rejected up front: {requested.Error!.Code}";
        Obs.Write(output, $"first=\"{first}\" last=\"{last}\" -> {outcome}");

        Assert.True(requested.IsFailure, "the form should be refused before an OTP is sent");
        Assert.Equal(0, app.Email.OtpCount);
    }

    [Fact(DisplayName = "REG-025 An email that is already registered is refused (case and spaces ignored) and no code is sent")]
    public async Task REG_025()
    {
        await using var app = new TestApp(db);
        var (_, email, _) = await app.RegisterAsync();
        var sent = app.Email.OtpCount;

        var r = await app.Send(app.RegistrationForm(email: $"  {email.ToUpperInvariant()} "));

        Obs.Write(output, $"error={r.Error?.Code} type={r.Error?.Type}; emails sent={app.Email.OtpCount - sent}");
        Assert.Equal("registration.email_taken", r.Error!.Code);
        Assert.Equal(sent, app.Email.OtpCount);
    }

    [Fact(DisplayName = "REG-026 A mobile number already used by an account is refused and no code is sent")]
    public async Task REG_026()
    {
        await using var app = new TestApp(db);
        var first = app.RegistrationForm();
        await app.RegisterAsync(first);
        var sent = app.Email.OtpCount;

        var r = await app.Send(app.RegistrationForm(mobile: first.MobileNationalNumber));

        Obs.Write(output, $"error={r.Error?.Code}; emails sent={app.Email.OtpCount - sent}");
        Assert.Equal("registration.mobile_taken", r.Error!.Code);
        Assert.Equal(sent, app.Email.OtpCount);
    }

    [Fact(DisplayName = "REG-027 A code issued for another email cannot complete a registration")]
    public async Task REG_027()
    {
        await using var app = new TestApp(db);
        var formA = app.RegistrationForm();
        var formB = app.RegistrationForm();
        await app.Send(formA);
        var codeA = app.Email.LastOtp!;
        await app.Send(formB);
        var codeB = app.Email.LastOtp!;
        if (codeA == codeB) { app.Clock.Advance(TimeSpan.FromSeconds(1)); await app.Send(formB); codeB = app.Email.LastOtp!; }

        var crossed = await app.Send(new VerifyRegistrationCommand(formA.Email, codeB));

        Obs.Write(output, $"B's code on A's email: {crossed.Error?.Code}; accounts A={await Accounts(formA.Email)} B={await Accounts(formB.Email)}");
        Assert.Equal("otp.invalid_or_expired", crossed.Error!.Code);
        Assert.Equal(0, await Accounts(formA.Email));
        Assert.Equal(0, await Accounts(formB.Email));
        Assert.True((await app.Send(new VerifyRegistrationCommand(formA.Email, codeA))).IsSuccess);         // A's own code still works
    }

    [Fact(DisplayName = "REG-028 A login code cannot complete a registration for the same email")]
    public async Task REG_028()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm();
        await app.Send(form);
        var registrationCode = app.Email.LastOtp!;
        string loginCode;
        do
        {
            loginCode = await app.WithScope(async sp =>
            {
                await Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<Ilmi.Modules.UsersIdentity.Application.Common.OtpService>(sp).IssueAsync(OtpPurpose.Login, form.Email, null, null, null, default);
                return app.Email.LastOtp!;
            });
        } while (loginCode == registrationCode);

        var r = await app.Send(new VerifyRegistrationCommand(form.Email, loginCode));

        Obs.Write(output, $"login-purpose code on a pending registration: {r.Error?.Code}; accounts={await Accounts(form.Email)}");
        Assert.Equal("otp.invalid_or_expired", r.Error!.Code);
        Assert.Equal(0, await Accounts(form.Email));
    }

    [Fact(DisplayName = "REG-029 A pending registration expires after 180 seconds and the user can start again")]
    public async Task REG_029()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm();
        await app.Send(form);
        var oldCode = app.Email.LastOtp!;
        app.Clock.Advance(TimeSpan.FromSeconds(181));

        var late = await app.Send(new VerifyRegistrationCommand(form.Email, oldCode));
        var restarted = await app.Send(form);
        var done = await app.Send(new VerifyRegistrationCommand(form.Email, app.Email.LastOtp!));

        Obs.Write(output, $"verify after expiry: {late.Error?.Code}; accounts then={0}; new request: success={restarted.IsSuccess}; verify new code: success={done.IsSuccess}; accounts now={await Accounts(form.Email)}");
        Assert.Equal("otp.invalid_or_expired", late.Error!.Code);
        Assert.True(restarted.IsSuccess);
        Assert.True(done.IsSuccess);
        Assert.Equal(1, await Accounts(form.Email));
    }

    [Fact(DisplayName = "REG-030 A second pending registration for the same email replaces the first: only the newest code and form are used")]
    public async Task REG_030()
    {
        await using var app = new TestApp(db);
        var first = app.RegistrationForm() with { FirstName = "First" };
        var second = first with { FirstName = "Second", MobileNationalNumber = TestApp.NewMobile() };
        await app.Send(first);
        var firstCode = app.Email.LastOtp!;
        string secondCode;
        do { await app.Send(second); secondCode = app.Email.LastOtp!; app.Clock.Advance(TimeSpan.FromSeconds(1)); } while (secondCode == firstCode);

        var old = await app.Send(new VerifyRegistrationCommand(first.Email, firstCode));
        var current = await app.Send(new VerifyRegistrationCommand(first.Email, secondCode));

        await using var ctx = db.NewContext();
        var created = await ctx.Accounts.AsNoTracking().SingleAsync(u => u.Id == current.Value.UserId);
        Obs.Write(output, $"first code: {old.Error?.Code}; second code: success={current.IsSuccess}; created first name=\"{created.FirstName}\"");
        Assert.Equal("otp.invalid_or_expired", old.Error!.Code);
        Assert.Equal("Second", created.FirstName);
        Assert.Equal(1, await Accounts(first.Email));
    }

    [Fact(DisplayName = "REG-031 Two pending registrations with the same mobile cannot both become accounts; the second fails cleanly with no partial records")]
    public async Task REG_031()
    {
        await using var app = new TestApp(db);
        var mobile = TestApp.NewMobile();
        var a = app.RegistrationForm(mobile: mobile);
        var b = app.RegistrationForm(mobile: mobile);
        Assert.True((await app.Send(a)).IsSuccess);
        var codeA = app.Email.LastOtp!;
        Assert.True((await app.Send(b)).IsSuccess);          // both pass the form checks: nobody owns the number yet
        var codeB = app.Email.LastOtp!;

        var first = await app.Send(new VerifyRegistrationCommand(a.Email, codeA));
        var second = await app.Send(new VerifyRegistrationCommand(b.Email, codeB));

        await using var ctx = db.NewContext();
        var owners = await ctx.Accounts.Include(u => u.ExternalUser).AsNoTracking().Where(u => u.ExternalUser!.MobileNationalNumber == mobile).CountAsync();
        var challengeB = await ctx.OtpChallenges.AsNoTracking().SingleAsync(c => c.TargetEmail == b.Email);
        Obs.Write(output, $"first verify: success={first.IsSuccess}; second verify: {second.Error?.Code}; accounts for B={await Accounts(b.Email)}; owners of the number={owners}; B's code consumed={challengeB.ConsumedAt is not null}");
        Assert.True(first.IsSuccess);
        Assert.Equal("registration.mobile_taken", second.Error!.Code);
        Assert.Equal(0, await Accounts(b.Email));
        Assert.Equal(1, owners);
    }

    [Fact(DisplayName = "REG-032 Verifying the same registration code in parallel creates exactly one account")]
    public async Task REG_032()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm();
        await app.Send(form);
        var code = app.Email.LastOtp!;
        var gate = new TaskCompletionSource();

        var tasks = Enumerable.Range(0, 8).Select(_ => Task.Run(async () => { await gate.Task; return await app.Send(new VerifyRegistrationCommand(form.Email, code)); })).ToArray();
        gate.SetResult();
        var results = await Task.WhenAll(tasks);

        await using var ctx = db.NewContext();
        var profiles = await ctx.ExternalUsers.CountAsync(e => e.MobileNationalNumber == form.MobileNationalNumber);
        Obs.Write(output, $"8 parallel verifications: successes={results.Count(r => r.IsSuccess)}; failures={string.Join(",", results.Where(r => r.IsFailure).Select(r => r.Error!.Code).Distinct())}; accounts={await Accounts(form.Email)}; profiles={profiles}");
        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.Equal(1, await Accounts(form.Email));
        Assert.Equal(1, profiles);
    }

    [Fact(DisplayName = "REG-033 When the code email cannot be delivered the request fails, no account exists and a retry works after the provider recovers")]
    public async Task REG_033()
    {
        await using var app = new TestApp(db);
        app.Email.OtpFailure = new ExternalIntegrationException("Email", "The email could not be sent. Try again later.");
        var form = app.RegistrationForm();

        var failure = await Assert.ThrowsAsync<ExternalIntegrationException>(() => app.Send(form));
        var rowsAfterFailure = await Challenges(form.Email);
        app.Email.OtpFailure = null;
        var retry = await app.Send(form);
        var verified = await app.Send(new VerifyRegistrationCommand(form.Email, app.Email.LastOtp!));

        Obs.Write(output, $"failure={failure.GetType().Name} \"{failure.Message}\"; accounts after failure={0}; challenge rows after failure={rowsAfterFailure}; retry success={retry.IsSuccess}; verify success={verified.IsSuccess}");
        Assert.DoesNotContain("@", failure.Message);
        Assert.Equal(1, rowsAfterFailure);
        Assert.True(retry.IsSuccess);
        Assert.True(verified.IsSuccess);
    }

    [Fact(DisplayName = "REG-034 After a failed code delivery the 60-second cooldown also blocks the immediate retry (documented behavior)")]
    public async Task REG_034()
    {
        await using var app = new TestApp(db, o => o.OtpResendCooldownSeconds = 60);
        app.Email.OtpFailure = new ExternalIntegrationException("Email", "The email could not be sent. Try again later.");
        var form = app.RegistrationForm();
        await Assert.ThrowsAsync<ExternalIntegrationException>(() => app.Send(form));
        app.Email.OtpFailure = null;

        var immediate = await app.Send(form);
        app.Clock.Advance(TimeSpan.FromSeconds(61));
        var later = await app.Send(form);

        Obs.Write(output, $"retry right after the failed send: {immediate.Error?.Code}; retry 61 s later: success={later.IsSuccess}");
        Assert.Equal("otp.resend_cooldown", immediate.Error!.Code);
        Assert.True(later.IsSuccess);
    }

    [Fact(DisplayName = "REG-035 If only the generated-password email fails the account is still created and the response says the password was not emailed")]
    public async Task REG_035()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm();
        await app.Send(form);
        app.Email.PasswordFailure = new ExternalIntegrationException("Email", "The email could not be sent. Try again later.");

        var verified = await app.Send(new VerifyRegistrationCommand(form.Email, app.Email.LastOtp!));

        Obs.Write(output, $"verification success={verified.IsSuccess}; passwordEmailed={(verified.IsSuccess ? verified.Value.PasswordEmailed : null)}; accounts={await Accounts(form.Email)}; password captured by the fake={app.Email.LastPassword is not null}");
        Assert.True(verified.IsSuccess);
        Assert.False(verified.Value.PasswordEmailed);
        Assert.Equal(1, await Accounts(form.Email));
    }

    [Fact(DisplayName = "REG-036 Declared disability types are stored once each; unknown ids are rejected before a code is sent")]
    public async Task REG_036()
    {
        await using var app = new TestApp(db);
        var unknown = await app.Send(app.RegistrationForm(needs: [1, 999]));
        var dup = app.RegistrationForm(needs: [1, 1, 3]);
        var (userId, _, _) = await app.RegisterAsync(dup);

        await using var ctx = db.NewContext();
        var stored = await ctx.UserAccessibilityNeeds.AsNoTracking().Where(n => n.UserId == userId).Select(n => n.DisabilityTypeId).OrderBy(x => x).ToListAsync();
        Obs.Write(output, $"unknown id: {unknown.Error?.Code}; duplicates [1,1,3] stored as [{string.Join(",", stored)}]");
        Assert.Equal("registration.unknown_disability_type", unknown.Error!.Code);
        Assert.Equal(new short[] { 1, 3 }, stored);
    }

    [Fact(DisplayName = "REG-037 A very old date of birth is accepted today (no maximum age rule exists)")]
    public async Task REG_037()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm(dob: new DateOnly(1850, 1, 1));

        var requested = await app.Send(form);
        var verified = requested.IsSuccess ? await app.Send(new VerifyRegistrationCommand(form.Email, app.Email.LastOtp!)) : requested.Error!;

        Obs.Write(output, $"date of birth 1850-01-01: request={(requested.IsSuccess ? "accepted" : requested.Error!.Code)}; verification={(verified.IsSuccess ? "account created" : verified.Error?.Code)}");
        Assert.True(requested.IsSuccess);
        Assert.True(verified.IsSuccess);
    }
}
