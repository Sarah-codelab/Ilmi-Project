using System.Security.Cryptography;
using Ilmi.Modules.UsersIdentity.Application;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Application.Commands.Identity;
using Ilmi.Modules.UsersIdentity.Application.Common;
using Ilmi.Modules.UsersIdentity.Domain.Entities;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Infrastructure;
using Ilmi.Modules.UsersIdentity.Infrastructure.ExternalServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.UsersIdentity.Tests;

public class OtpChallengeCooldownDomainTests
{
    private static readonly DateTime Now = new(2026, 11, 25, 10, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(180);

    [Fact]
    public void A_new_challenge_is_in_cooldown_until_the_cooldown_has_passed()
    {
        var otp = OtpChallenge.Issue(OtpPurpose.Login, "a@b.co", null, null, [1], Now, Lifetime);
        Assert.Equal(Now, otp.LastSentAt);
        Assert.True(otp.IsInCooldown(Now.AddSeconds(59), TimeSpan.FromSeconds(60)));
        Assert.False(otp.IsInCooldown(Now.AddSeconds(60), TimeSpan.FromSeconds(60)));
        Assert.False(otp.IsInCooldown(Now, TimeSpan.Zero));                       // a zero cooldown disables it
    }

    [Fact]
    public void A_resend_restarts_the_cooldown_but_keeps_the_failed_attempts()
    {
        var otp = OtpChallenge.Issue(OtpPurpose.Login, "a@b.co", null, null, [1], Now, Lifetime);
        otp.RegisterFailedAttempt();
        otp.Reissue([2], Now.AddSeconds(70), Lifetime);
        Assert.Equal(Now.AddSeconds(70), otp.LastSentAt);
        Assert.True(otp.IsInCooldown(Now.AddSeconds(100), TimeSpan.FromSeconds(60)));
        Assert.Equal(1, otp.AttemptCount);                                         // never reset by a resend
    }
}

public class OtpOptionsValidationTests
{
    [Fact]
    public void The_defaults_are_valid_and_unchanged()
    {
        var o = new IdentitySecurityOptions();
        o.ValidateOtp();
        Assert.Equal(4, o.OtpLength);
        Assert.Equal(180, o.OtpExpirySeconds);
        Assert.Equal(60, o.OtpResendCooldownSeconds);
        Assert.Equal(5, o.OtpMaxRequests);
    }

    [Theory]
    [InlineData(nameof(IdentitySecurityOptions.OtpLength), 3)]
    [InlineData(nameof(IdentitySecurityOptions.OtpLength), 10)]
    [InlineData(nameof(IdentitySecurityOptions.OtpExpirySeconds), 0)]
    [InlineData(nameof(IdentitySecurityOptions.OtpMaxAttempts), 0)]
    [InlineData(nameof(IdentitySecurityOptions.OtpResendCooldownSeconds), -1)]
    [InlineData(nameof(IdentitySecurityOptions.OtpResendCooldownSeconds), 181)]   // longer than the code lives
    [InlineData(nameof(IdentitySecurityOptions.OtpMaxRequests), 0)]
    [InlineData(nameof(IdentitySecurityOptions.OtpRequestWindowMinutes), 0)]
    public void An_unusable_value_is_rejected_and_the_message_names_the_setting(string setting, int value)
    {
        var o = new IdentitySecurityOptions();
        typeof(IdentitySecurityOptions).GetProperty(setting)!.SetValue(o, value);
        var ex = Assert.Throws<InvalidOperationException>(o.ValidateOtp);
        Assert.Contains($"UsersIdentity:Security:{setting}", ex.Message);
    }

    [Fact]
    public void The_host_registration_fails_at_startup_for_a_bad_setting_or_a_missing_secret()
    {
        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddUsersIdentityApplication(new IdentitySecurityOptions { OtpMaxRequests = 0 }));

        var goodKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddUsersIdentityInfrastructure("Server=x", new IdentityCryptoOptions { PayloadEncryptionKey = goodKey }, new IdentitySecurityOptions()));
        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddUsersIdentityInfrastructure("Server=x", new IdentityCryptoOptions { OtpHmacKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(8)), PayloadEncryptionKey = goodKey }, new IdentitySecurityOptions()));
    }
}

[Collection("sql")]
public class OtpHardeningFlowTests(SqlServerFixture db)
{
    private static string Wrong(string good) => ((int.Parse(good) + 1) % 10000).ToString("D4");

    [Fact]
    public async Task Resend_is_refused_during_the_cooldown_and_allowed_after_it()
    {
        await using var app = new TestApp(db, o => o.OtpResendCooldownSeconds = 60);
        var form = app.RegistrationForm();
        await app.Send(form);
        var resend = new ResendOtpCommand(OtpPurpose.Registration, form.Email);

        Assert.Equal("otp.resend_cooldown", (await app.Send(resend)).Error!.Code);
        Assert.Equal(1, app.Email.OtpCount);                                       // nothing was sent
        app.Clock.Advance(TimeSpan.FromSeconds(59));
        Assert.Equal("otp.resend_cooldown", (await app.Send(resend)).Error!.Code);
        app.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True((await app.Send(resend)).IsSuccess);
        Assert.Equal(2, app.Email.OtpCount);
        Assert.Equal("otp.resend_cooldown", (await app.Send(resend)).Error!.Code); // the resend restarted the cooldown
    }

    [Fact]
    public async Task Resend_keeps_the_same_row_and_does_not_reset_the_failed_attempts()
    {
        await using var app = new TestApp(db, o => o.OtpResendCooldownSeconds = 60);
        var form = app.RegistrationForm();
        await app.Send(form);
        await app.Send(new VerifyRegistrationCommand(form.Email, Wrong(app.Email.LastOtp!)));
        await app.Send(new VerifyRegistrationCommand(form.Email, Wrong(app.Email.LastOtp!)));
        app.Clock.Advance(TimeSpan.FromSeconds(61));
        Assert.True((await app.Send(new ResendOtpCommand(OtpPurpose.Registration, form.Email))).IsSuccess);

        await using var ctx = db.NewContext();
        var row = await ctx.OtpChallenges.AsNoTracking().SingleAsync(c => c.TargetEmail == form.Email);
        Assert.Equal(2, row.AttemptCount);
        Assert.Equal(1, row.ResendCount);
        Assert.Equal(app.Clock.Now.UtcDateTime, row.LastSentAt);
    }

    [Fact]
    public async Task A_new_code_for_the_same_email_and_purpose_is_also_subject_to_the_cooldown()
    {
        await using var app = new TestApp(db, o => o.OtpResendCooldownSeconds = 60);
        var form = app.RegistrationForm();
        Assert.True((await app.Send(form)).IsSuccess);
        Assert.Equal("otp.resend_cooldown", (await app.Send(form)).Error!.Code);
        app.Clock.Advance(TimeSpan.FromSeconds(60));
        Assert.True((await app.Send(form)).IsSuccess);
    }

    [Fact]
    public async Task Codes_per_email_are_limited_within_the_window_and_allowed_again_after_it()
    {
        await using var app = new TestApp(db);      // cooldown 0, five requests per ten minutes
        var form = app.RegistrationForm();
        for (var i = 0; i < 5; i++) Assert.True((await app.Send(form)).IsSuccess, $"request {i + 1}");
        Assert.Equal("otp.request_limit_reached", (await app.Send(form)).Error!.Code);
        Assert.Equal(5, app.Email.OtpCount);

        app.Clock.Advance(TimeSpan.FromMinutes(10).Add(TimeSpan.FromSeconds(1)));
        Assert.True((await app.Send(form)).IsSuccess);
    }

    [Fact]
    public async Task The_request_limit_counts_resends_and_every_purpose_for_the_email()
    {
        await using var app = new TestApp(db, o => o.OtpMaxRequests = 3);
        var form = app.RegistrationForm();
        await app.Send(form);                                                                      // 1
        Assert.True((await app.Send(new ResendOtpCommand(OtpPurpose.Registration, form.Email))).IsSuccess);   // 2
        await app.WithScope(async sp =>
            await sp.GetRequiredService<OtpService>().IssueAsync(OtpPurpose.PasswordReset, form.Email, null, null, null, default));   // 3
        Assert.Equal("otp.request_limit_reached", (await app.Send(new ResendOtpCommand(OtpPurpose.Registration, form.Email))).Error!.Code);
    }

    [Fact]
    public async Task A_different_email_is_not_affected_by_another_emails_limit()
    {
        await using var app = new TestApp(db, o => o.OtpMaxRequests = 1);
        Assert.True((await app.Send(app.RegistrationForm())).IsSuccess);
        Assert.True((await app.Send(app.RegistrationForm())).IsSuccess);
    }

    [Fact]
    public async Task Issuing_a_new_code_retires_the_previous_one()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm();
        await app.Send(form);
        var first = app.Email.LastOtp!;
        await app.Send(form);
        var second = app.Email.LastOtp!;
        Assert.NotEqual(first, second);

        await using (var ctx = db.NewContext())
        {
            var rows = await ctx.OtpChallenges.AsNoTracking().Where(c => c.TargetEmail == form.Email).ToListAsync();
            Assert.Equal(2, rows.Count);
            Assert.Single(rows, r => r.ConsumedAt is null);                         // only the newest challenge is still open
            Assert.All(rows.Where(r => r.ConsumedAt is not null), r => Assert.Null(r.PendingPayload));
        }
        Assert.Equal("otp.invalid_or_expired", (await app.Send(new VerifyRegistrationCommand(form.Email, first))).Error!.Code);
        Assert.True((await app.Send(new VerifyRegistrationCommand(form.Email, second))).IsSuccess);
    }

    [Fact]
    public async Task A_code_can_be_consumed_only_once_even_when_verified_concurrently()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm();
        await app.Send(form);
        var code = app.Email.LastOtp!;

        var attempts = Enumerable.Range(0, 12).Select(_ => Task.Run(() => app.WithScope(sp =>
            sp.GetRequiredService<OtpService>().VerifyAsync(OtpPurpose.Registration, form.Email, code, default)
              .ContinueWith(t => t.Result)))).ToArray();
        var results = await Task.WhenAll(attempts);

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => r.IsFailure), r => Assert.Equal("otp.invalid_or_expired", r.Error!.Code));
        await using var ctx = db.NewContext();
        Assert.NotNull((await ctx.OtpChallenges.AsNoTracking().SingleAsync(c => c.TargetEmail == form.Email)).ConsumedAt);
    }

    [Fact]
    public async Task An_expired_code_cannot_be_consumed()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm();
        await app.Send(form);
        var id = await app.WithScope(async sp => (await sp.GetRequiredService<IOtpRepository>().GetLatestAsync(OtpPurpose.Registration, form.Email, default))!.Id);
        var expired = app.Clock.Now.UtcDateTime.AddSeconds(181);
        Assert.False(await app.WithScope(sp => sp.GetRequiredService<IOtpRepository>().TryConsumeAsync(id, expired, default)));
        Assert.True(await app.WithScope(sp => sp.GetRequiredService<IOtpRepository>().TryConsumeAsync(id, app.Clock.Now.UtcDateTime, default)));
        Assert.False(await app.WithScope(sp => sp.GetRequiredService<IOtpRepository>().TryConsumeAsync(id, app.Clock.Now.UtcDateTime, default)));
    }

    [Fact]
    public async Task Password_reset_requests_do_not_reveal_the_cooldown_or_limit_for_an_account()
    {
        await using var app = new TestApp(db, o => o.OtpResendCooldownSeconds = 60);
        var (_, email, _) = await app.RegisterAsync();
        app.Clock.Advance(TimeSpan.FromSeconds(61));

        Assert.True((await app.Send(new RequestPasswordResetCommand(email))).IsSuccess);
        var sent = app.Email.OtpCount;
        Assert.True((await app.Send(new RequestPasswordResetCommand(email))).IsSuccess);        // inside the cooldown: same answer, no mail
        Assert.Equal(sent, app.Email.OtpCount);
        Assert.True((await app.Send(new RequestPasswordResetCommand(TestApp.NewEmail()))).IsSuccess);   // unknown address: same answer
    }
}
