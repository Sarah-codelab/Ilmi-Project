using Ilmi.Modules.UsersIdentity.Domain.Entities;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Infrastructure.Persistence.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ilmi.Modules.UsersIdentity.Infrastructure.Persistence.Configurations;

/// <summary>users.user_logins: Identity's login table with four columns of ours. One Google/Apple identity per account.</summary>
public sealed class ApplicationUserLoginConfiguration : IEntityTypeConfiguration<ApplicationUserLogin>
{
    public void Configure(EntityTypeBuilder<ApplicationUserLogin> b)
    {
        b.ToTable("user_logins", t => t.HasCheckConstraint("ck_user_logins_provider", SqlChecks.In<ExternalProvider>("login_provider")));
        b.Property(x => x.ProviderEmail).HasMaxLength(254).IsRequired();
        // One social identity per account (C4). The primary key (provider, provider key) already makes an identity belong to one account.
        b.HasIndex(x => x.UserId).IsUnique().HasDatabaseName("ux_user_logins_user_id");
    }
}

public sealed class OtpChallengeConfiguration : IEntityTypeConfiguration<OtpChallenge>
{
    public void Configure(EntityTypeBuilder<OtpChallenge> b)
    {
        b.ToTable("otp_challenges", t => t.HasCheckConstraint("ck_otp_challenges_purpose", SqlChecks.In<OtpPurpose>("purpose")));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(25).IsUnicode(false).IsRequired();
        b.Property(x => x.TargetEmail).HasMaxLength(254).IsRequired();
        b.Property(x => x.CodeHash).HasColumnType("binary(32)").IsRequired();                       // keyed hash, never the code
        b.Property(x => x.PendingPayload).HasColumnType("varbinary(max)");                           // ciphertext bytes
        b.Property(x => x.AttemptCount).HasDefaultValue((byte)0);
        b.Property(x => x.ResendCount).HasDefaultValue((byte)0);
        b.Property(x => x.LastSentAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.InitiatedByUserId).HasColumnName("initiated_by_user_id");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.HasIndex(x => new { x.TargetEmail, x.LastSentAt }).HasDatabaseName("ix_otp_challenges_target_last_sent");
        b.HasIndex(x => new { x.TargetEmail, x.Purpose, x.CreatedAt }).IsDescending(false, false, true).HasDatabaseName("ix_otp_challenges_target_purpose_created");
        b.HasIndex(x => x.ExpiresAt).HasDatabaseName("ix_otp_challenges_expires_at");
        b.HasIndex(x => x.UserId).HasDatabaseName("ix_otp_challenges_user_id");
        b.HasIndex(x => x.InitiatedByUserId).HasDatabaseName("ix_otp_challenges_initiated_by_user_id");
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.InitiatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Primary key (scope, scope_key). No foreign key: the scope is a hash of an email, or of a Parent's id.</summary>
public sealed class VerificationLockoutConfiguration : IEntityTypeConfiguration<VerificationLockout>
{
    public void Configure(EntityTypeBuilder<VerificationLockout> b)
    {
        b.ToTable("verification_lockouts", t => t.HasCheckConstraint("ck_verification_lockouts_scope", SqlChecks.In<VerificationScope>("scope")));
        b.HasKey(x => new { x.Scope, x.ScopeKey });
        b.Property(x => x.Scope).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        b.Property(x => x.ScopeKey).HasMaxLength(64).IsUnicode(false);
        b.HasIndex(x => x.LockedUntil).HasDatabaseName("ix_verification_lockouts_locked_until");
    }
}

public sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> b)
    {
        b.ToTable("user_sessions", t =>
        {
            t.HasCheckConstraint("ck_user_sessions_client_type", SqlChecks.In<ClientType>("client_type"));
            t.HasCheckConstraint("ck_user_sessions_revoked_reason", SqlChecks.In<SessionRevokedReason>("revoked_reason", nullable: true));
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ClientType).HasConversion<string>().HasMaxLength(6).IsUnicode(false).IsRequired();
        b.Property(x => x.DeviceId).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.RefreshTokenHash).HasColumnType("binary(32)").IsRequired();                // hash of the token, never the token
        b.Property(x => x.RevokedReason).HasConversion<string>().HasMaxLength(30).IsUnicode(false);
        b.HasIndex(x => x.RefreshTokenHash).IsUnique().HasDatabaseName("ux_user_sessions_token_hash");
        b.HasIndex(x => x.UserId).HasFilter("[revoked_at] IS NULL").HasDatabaseName("ix_user_sessions_user_active");
        b.HasIndex(x => x.ExpiresAt).HasDatabaseName("ix_user_sessions_expires_at");
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Device-bound public key. No PIN, no passcode hash, no biometric data is stored.</summary>
public sealed class QuickLoginRegistrationConfiguration : IEntityTypeConfiguration<QuickLoginRegistration>
{
    public void Configure(EntityTypeBuilder<QuickLoginRegistration> b)
    {
        b.ToTable("quick_login_registrations", t =>
        {
            t.HasCheckConstraint("ck_quick_login_platform", SqlChecks.In<DevicePlatform>("platform"));
            t.HasCheckConstraint("ck_quick_login_revoked_reason", SqlChecks.In<QuickLoginRevokedReason>("revoked_reason", nullable: true));
            t.HasCheckConstraint("ck_quick_login_state",
                "([is_enabled] = 1 AND [revoked_at] IS NULL) OR ([is_enabled] = 0 AND [revoked_at] IS NOT NULL)");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.DeviceId).HasMaxLength(100).IsUnicode(false).IsRequired();
        b.Property(x => x.Platform).HasConversion<string>().HasMaxLength(7).IsUnicode(false).IsRequired();
        b.Property(x => x.PublicKey).HasColumnType("varbinary(512)").IsRequired();
        b.Property(x => x.KeyAlgorithm).HasMaxLength(10).IsUnicode(false).IsRequired();
        b.Property(x => x.KeyFingerprint).HasColumnType("binary(32)").IsRequired();
        b.Property(x => x.ChallengeNonce).HasColumnType("binary(32)");
        b.Property(x => x.RevokedReason).HasConversion<string>().HasMaxLength(25).IsUnicode(false);
        b.HasIndex(x => x.KeyFingerprint).IsUnique().HasDatabaseName("ux_quick_login_key_fingerprint");
        // Only one enabled registration per device: enabling a different user on a device disables the previous one first.
        b.HasIndex(x => x.DeviceId).IsUnique().HasFilter("[is_enabled] = 1").HasDatabaseName("ux_quick_login_device_enabled");
        b.HasIndex(x => x.UserId).HasDatabaseName("ix_quick_login_user_id");
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Append-only: the persistence interceptor rejects any update or delete.</summary>
public sealed class LoginAuditConfiguration : IEntityTypeConfiguration<LoginAudit>
{
    public void Configure(EntityTypeBuilder<LoginAudit> b)
    {
        b.ToTable("login_audit", t =>
        {
            t.HasCheckConstraint("ck_login_audit_method", SqlChecks.In<LoginMethod>("login_method"));
            t.HasCheckConstraint("ck_login_audit_outcome", SqlChecks.In<LoginOutcome>("outcome"));
            t.HasCheckConstraint("ck_login_audit_client_type", SqlChecks.In<ClientType>("client_type"));
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.LoginMethod).HasConversion<string>().HasMaxLength(12).IsUnicode(false).IsRequired();
        b.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(30).IsUnicode(false).IsRequired();
        b.Property(x => x.EmailMasked).HasMaxLength(254);
        b.Property(x => x.ClientType).HasConversion<string>().HasMaxLength(6).IsUnicode(false).IsRequired();
        b.Property(x => x.DeviceId).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.IpAddress).HasMaxLength(45).IsUnicode(false);
        b.HasIndex(x => new { x.UserId, x.OccurredAt }).IsDescending(false, true).HasDatabaseName("ix_login_audit_user_occurred");
        b.HasIndex(x => x.OccurredAt).HasDatabaseName("ix_login_audit_occurred_at");
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
