using Ilmi.Modules.UsersIdentity.Application.Common;
using Ilmi.Modules.UsersIdentity.Domain.Entities;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>
/// Parallel requests for one email, each in its own scope and database connection, against real SQL Server.
/// The per-email lock must make the counters exact: nothing is lost, nothing is counted twice, no limit is overshot.
/// </summary>
[Collection("sql")]
public class OtpConcurrencyTests(SqlServerFixture db)
{
    private const OtpPurpose Purpose = OtpPurpose.Registration;

    private static string Wrong(string good) => ((int.Parse(good) + 1) % 10000).ToString("D4");

    /// <summary>Starts <paramref name="count"/> operations together (a barrier releases them at once) and returns every result.</summary>
    private static async Task<T[]> InParallel<T>(int count, Func<int, Task<T>> work)
    {
        var gate = new TaskCompletionSource();
        var tasks = Enumerable.Range(0, count).Select(i => Task.Run(async () => { await gate.Task; return await work(i); })).ToArray();
        gate.SetResult();
        return await Task.WhenAll(tasks);
    }

    private static Task<Result<VerifiedOtp>> Verify(TestApp app, string email, string code) =>
        app.WithScope(sp => sp.GetRequiredService<OtpService>().VerifyAsync(Purpose, email, code, default));

    private async Task<(OtpChallenge Challenge, VerificationLockout? Lockout)> StoredState(string email)
    {
        await using var ctx = db.NewContext();
        var challenge = await ctx.OtpChallenges.AsNoTracking().SingleAsync(c => c.TargetEmail == email);
        var key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(EmailKey(email))));   // same as the service: hex SHA-256 of the normalised email
        var lockout = await ctx.VerificationLockouts.AsNoTracking().SingleOrDefaultAsync(l => l.Scope == VerificationScope.OtpEmail && l.ScopeKey == key);
        return (challenge, lockout);
    }

    private static string EmailKey(string email) => Ilmi.Modules.UsersIdentity.Domain.ValueObjects.EmailAddress.Normalize(email);

    [Fact]
    public async Task Parallel_wrong_codes_are_all_counted_and_none_is_lost()
    {
        const int attempts = 30;
        await using var app = new TestApp(db, o => o.OtpMaxAttempts = 100);        // high enough that no lock interferes
        var form = app.RegistrationForm();
        await app.Send(form);
        var wrong = Wrong(app.Email.LastOtp!);

        var results = await InParallel(attempts, _ => Verify(app, form.Email, wrong));

        Assert.All(results, r => Assert.Equal("otp.invalid_or_expired", r.Error!.Code));
        var (challenge, lockout) = await StoredState(form.Email);
        Assert.Equal(attempts, challenge.AttemptCount);                              // exactly once each: no undercount, no double count
        Assert.Equal(attempts, lockout!.FailedCount);
        Assert.Null(lockout.LockedUntil);
    }

    [Fact]
    public async Task Parallel_wrong_codes_cannot_exceed_the_attempt_limit()
    {
        await using var app = new TestApp(db);                                       // five attempts
        var form = app.RegistrationForm();
        await app.Send(form);
        var wrong = Wrong(app.Email.LastOtp!);

        var results = await InParallel(25, _ => Verify(app, form.Email, wrong));

        Assert.Equal(4, results.Count(r => r.Error!.Code == "otp.invalid_or_expired"));   // attempts 1..4
        Assert.Equal(21, results.Count(r => r.Error!.Code == "otp.locked"));              // the 5th locks; every later request is refused
        var (challenge, lockout) = await StoredState(form.Email);
        Assert.Equal(5, challenge.AttemptCount);                                         // never more than the configured maximum
        Assert.NotNull(lockout!.LockedUntil);
        Assert.NotNull(challenge.ConsumedAt);                                            // a locked-out challenge can never verify
    }

    [Fact]
    public async Task A_right_code_racing_the_last_wrong_attempts_either_wins_or_is_locked_out_never_both()
    {
        for (var round = 0; round < 4; round++)
        {
            await using var app = new TestApp(db);
            var form = app.RegistrationForm();
            await app.Send(form);
            var good = app.Email.LastOtp!;
            var wrong = Wrong(good);
            for (var i = 0; i < 4; i++) await Verify(app, form.Email, wrong);             // one attempt left

            var results = await InParallel(6, i => Verify(app, form.Email, i % 2 == 0 ? good : wrong));

            var successes = results.Count(r => r.IsSuccess);
            var (challenge, lockout) = await StoredState(form.Email);
            Assert.True(successes <= 1, "a code is accepted at most once");
            // The 5th failure and the right code are serialised: whichever came first decides, the other must see its effect.
            Assert.Equal(successes == 1, lockout is null or { LockedUntil: null });
            Assert.NotNull(challenge.ConsumedAt);
            Assert.All(results.Where(r => r.IsFailure), r => Assert.Contains(r.Error!.Code, new[] { "otp.invalid_or_expired", "otp.locked" }));
        }
    }

    [Fact]
    public async Task A_correct_code_is_consumed_once_and_the_same_wrong_attempts_do_not_overwrite_that()
    {
        await using var app = new TestApp(db, o => o.OtpMaxAttempts = 100);
        var form = app.RegistrationForm();
        await app.Send(form);
        var good = app.Email.LastOtp!;
        var wrong = Wrong(good);

        var results = await InParallel(20, i => Verify(app, form.Email, i % 4 == 0 ? good : wrong));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        var (challenge, _) = await StoredState(form.Email);
        Assert.NotNull(challenge.ConsumedAt);                                            // the failures never un-consume it
        Assert.Null(challenge.PendingPayload);
        Assert.Equal("otp.invalid_or_expired", (await Verify(app, form.Email, good)).Error!.Code);   // and it cannot be used afterwards
    }

    [Fact]
    public async Task Parallel_resends_cannot_bypass_the_cooldown()
    {
        await using var app = new TestApp(db, o => o.OtpResendCooldownSeconds = 60);
        var form = app.RegistrationForm();
        await app.Send(form);
        app.Clock.Advance(TimeSpan.FromSeconds(61));

        var results = await InParallel(8, _ => app.WithScope(sp => sp.GetRequiredService<OtpService>().ResendAsync(Purpose, form.Email, default)));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.Equal(7, results.Count(r => r.IsFailure && r.Error!.Code == "otp.resend_cooldown"));
        var (challenge, _) = await StoredState(form.Email);
        Assert.Equal(1, challenge.ResendCount);
    }

    [Fact]
    public async Task Parallel_new_codes_cannot_bypass_the_cooldown_or_leave_several_open_challenges()
    {
        await using var app = new TestApp(db, o => o.OtpResendCooldownSeconds = 60);
        var email = TestApp.NewEmail();

        var results = await InParallel(8, _ => app.WithScope(sp =>
            sp.GetRequiredService<OtpService>().IssueAsync(Purpose, email, null, null, null, default)));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        await using var ctx = db.NewContext();
        Assert.Equal(1, await ctx.OtpChallenges.CountAsync(c => c.TargetEmail == email));
    }

    [Fact]
    public async Task Parallel_new_codes_cannot_exceed_the_request_limit()
    {
        await using var app = new TestApp(db);                                       // cooldown off, five requests per window
        var email = TestApp.NewEmail();

        var results = await InParallel(12, _ => app.WithScope(sp =>
            sp.GetRequiredService<OtpService>().IssueAsync(Purpose, email, null, null, null, default)));

        Assert.Equal(5, results.Count(r => r.IsSuccess));
        Assert.Equal(7, results.Count(r => r.IsFailure && r.Error!.Code == "otp.request_limit_reached"));
        await using var ctx = db.NewContext();
        Assert.Equal(1, await ctx.OtpChallenges.CountAsync(c => c.TargetEmail == email && c.ConsumedAt == null));   // only the newest stays open
    }

    [Fact]
    public async Task Lockout_behaviour_is_unchanged_when_requests_are_sequential()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm();
        await app.Send(form);
        var good = app.Email.LastOtp!;
        var wrong = Wrong(good);

        for (var i = 0; i < 4; i++) Assert.Equal("otp.invalid_or_expired", (await Verify(app, form.Email, wrong)).Error!.Code);
        Assert.Equal("otp.locked", (await Verify(app, form.Email, wrong)).Error!.Code);
        Assert.Equal("otp.locked", (await Verify(app, form.Email, good)).Error!.Code);

        app.Clock.Advance(TimeSpan.FromMinutes(10).Add(TimeSpan.FromSeconds(1)));
        Assert.True((await app.Send(form)).IsSuccess);
        Assert.True((await Verify(app, form.Email, app.Email.LastOtp!)).IsSuccess);
    }
}
