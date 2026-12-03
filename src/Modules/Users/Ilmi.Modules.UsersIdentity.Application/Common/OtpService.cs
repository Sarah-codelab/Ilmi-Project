using System.Security.Cryptography;
using System.Text;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Domain.Entities;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Domain.ValueObjects;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.UsersIdentity.Application.Common;

public sealed record IssuedOtp(DateTime ExpiresAt, int ResendsRemaining);

/// <summary>What a successful verification yields. The payload is still encrypted; the caller decrypts it.</summary>
public sealed record VerifiedOtp(Guid? UserId, Guid? InitiatedByUserId, byte[]? EncryptedPayload);

/// <summary>
/// Email OTP lifecycle: issue, verify (single use, expiry, attempt limit with a temporary lock) and resend.
/// Only keyed hashes are stored; codes are never logged. Failure paths persist their counters themselves.
/// Concurrency: every decision (issue, resend, verify) for one email runs in a transaction that first takes a per-email
/// database lock (<see cref="IOtpRepository.LockVerificationScopeAsync"/>) and then reads its state fresh. Parallel requests
/// for the same email therefore run one after another: a failed attempt is counted exactly once, the attempt limit cannot be
/// overshot, the cooldown and request limit cannot be bypassed, and a right code cannot slip past a lock that a parallel
/// request has just set. The email itself is sent after the transaction commits.
/// </summary>
public sealed class OtpService(
    IOtpRepository otps, IOtpCodeService codes, IIdentityEmailSender email, IUnitOfWork uow,
    TimeProvider clock, IdentitySecurityOptions options)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>A code that was stored and now has to be emailed (after the transaction committed).</summary>
    private sealed record Stored(string Target, string Code, DateTime ExpiresAt, int ResendsRemaining);

    public async Task<Result<IssuedOtp>> IssueAsync(OtpPurpose purpose, string emailAddress, Guid? userId, Guid? initiatedBy,
        byte[]? encryptedPayload, CancellationToken ct)
    {
        var normalized = EmailAddress.Normalize(emailAddress);
        var target = emailAddress.Trim();
        Result<Stored> outcome = IdentityErrors.OtpInvalid;
        await InScopeAsync(normalized, async token =>
        {
            var now = Now;
            var lockout = await otps.GetLockoutAsync(VerificationScope.OtpEmail, ScopeKey(normalized), token);
            if (lockout?.IsLocked(now) == true) { outcome = IdentityErrors.OtpLocked; return; }

            // Cooldown: not while the code just sent for this email and purpose is still unconsumed and recent.
            var previous = await otps.GetLatestAsync(purpose, target, token);
            if (previous is { IsConsumed: false } && previous.IsInCooldown(now, options.OtpResendCooldown)) { outcome = IdentityErrors.OtpCooldown; return; }
            if (await RequestLimitReachedAsync(target, now, token)) { outcome = IdentityErrors.OtpRequestLimit; return; }

            // Policy: a newly issued code retires every earlier unconsumed challenge of the same email and purpose.
            await otps.SupersedeActiveAsync(purpose, target, now, token);

            var code = codes.GenerateCode();
            var challenge = OtpChallenge.Issue(purpose, target, userId, initiatedBy,
                codes.Hash(purpose, normalized, code), now, options.OtpLifetime, encryptedPayload);
            otps.Add(challenge);
            await uow.SaveChangesAsync(token);
            outcome = new Stored(challenge.TargetEmail, code, challenge.ExpiresAt, options.OtpMaxResends - challenge.ResendCount);
        }, ct);
        return await DeliverAsync(purpose, outcome, ct);
    }

    public async Task<Result<VerifiedOtp>> VerifyAsync(OtpPurpose purpose, string emailAddress, string code, CancellationToken ct)
    {
        var normalized = EmailAddress.Normalize(emailAddress);
        var scope = ScopeKey(normalized);
        Result<VerifiedOtp> outcome = IdentityErrors.OtpInvalid;
        await InScopeAsync(normalized, async token =>
        {
            var now = Now;
            var lockout = await otps.GetLockoutAsync(VerificationScope.OtpEmail, scope, token);
            if (lockout?.IsLocked(now) == true) { outcome = IdentityErrors.OtpLocked; return; }

            var challenge = await otps.GetLatestAsync(purpose, emailAddress.Trim(), token);
            if (challenge is null || !challenge.IsUsable(now)) { outcome = IdentityErrors.OtpInvalid; return; }

            var supplied = codes.Hash(purpose, normalized, code.Trim());
            if (!CryptographicOperations.FixedTimeEquals(supplied, challenge.CodeHash))
            {
                challenge.RegisterFailedAttempt();
                if (lockout is null) { lockout = VerificationLockout.Create(VerificationScope.OtpEmail, scope, now); otps.Add(lockout); }
                var locked = lockout.RegisterFailure(now, options.OtpMaxAttempts, TimeSpan.FromMinutes(options.OtpLockMinutes));
                if (locked) challenge.Consume(now);   // a locked-out challenge can never verify
                await uow.SaveChangesAsync(token);
                outcome = locked ? IdentityErrors.OtpLocked : IdentityErrors.OtpInvalid;
                return;
            }

            // Single use: the conditional UPDATE is the final guard (it also protects any other code path that consumes challenges).
            var result = new VerifiedOtp(challenge.UserId, challenge.InitiatedByUserId, challenge.PendingPayload);
            if (!await otps.TryConsumeAsync(challenge.Id, now, token)) { outcome = IdentityErrors.OtpInvalid; return; }
            if (lockout is not null)
            {
                lockout.Reset(now);
                await uow.SaveChangesAsync(token);
            }
            outcome = result;
        }, ct);
        return outcome;
    }

    public async Task<Result<IssuedOtp>> ResendAsync(OtpPurpose purpose, string emailAddress, CancellationToken ct)
    {
        var normalized = EmailAddress.Normalize(emailAddress);
        Result<Stored> outcome = IdentityErrors.OtpInvalid;
        await InScopeAsync(normalized, async token =>
        {
            var now = Now;
            var lockout = await otps.GetLockoutAsync(VerificationScope.OtpEmail, ScopeKey(normalized), token);
            if (lockout?.IsLocked(now) == true) { outcome = IdentityErrors.OtpLocked; return; }

            var challenge = await otps.GetLatestAsync(purpose, emailAddress.Trim(), token);
            if (challenge is null || challenge.IsConsumed) { outcome = IdentityErrors.OtpNothingToResend; return; }
            if (!challenge.CanResend(options.OtpMaxResends)) { outcome = IdentityErrors.OtpResendLimit; return; }
            if (challenge.IsInCooldown(now, options.OtpResendCooldown)) { outcome = IdentityErrors.OtpCooldown; return; }
            if (await RequestLimitReachedAsync(challenge.TargetEmail, now, token)) { outcome = IdentityErrors.OtpRequestLimit; return; }

            var code = codes.GenerateCode();
            challenge.Reissue(codes.Hash(purpose, normalized, code), now, options.OtpLifetime);
            await uow.SaveChangesAsync(token);
            outcome = new Stored(challenge.TargetEmail, code, challenge.ExpiresAt, options.OtpMaxResends - challenge.ResendCount);
        }, ct);
        return await DeliverAsync(purpose, outcome, ct);
    }

    /// <summary>Runs <paramref name="work"/> in a transaction that holds the per-email lock, so requests for one email never interleave.</summary>
    private Task InScopeAsync(string normalizedEmail, Func<CancellationToken, Task> work, CancellationToken ct) =>
        uow.ExecuteInTransactionAsync(async token =>
        {
            await otps.LockVerificationScopeAsync(VerificationScope.OtpEmail, ScopeKey(normalizedEmail), token);
            await work(token);
        }, ct);

    private async Task<Result<IssuedOtp>> DeliverAsync(OtpPurpose purpose, Result<Stored> stored, CancellationToken ct)
    {
        if (stored.IsFailure) return stored.Error!;
        var s = stored.Value;
        await email.SendOtpAsync(s.Target, purpose, s.Code, options.OtpLifetime, ct);
        return new IssuedOtp(s.ExpiresAt, s.ResendsRemaining);
    }

    /// <summary>Generation limit: at most <c>OtpMaxRequests</c> codes per email (all purposes) within <c>OtpRequestWindow</c>.</summary>
    private async Task<bool> RequestLimitReachedAsync(string targetEmail, DateTime now, CancellationToken ct) =>
        await otps.CountRecentSendsAsync(targetEmail, now - options.OtpRequestWindow, ct) >= options.OtpMaxRequests;

    /// <summary>All OTP purposes share ONE counter per email (C2): the key is the hex SHA-256 of the normalised email, so no address is stored in the lockout table.</summary>
    internal static string ScopeKey(string normalizedEmail) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedEmail)));
}
