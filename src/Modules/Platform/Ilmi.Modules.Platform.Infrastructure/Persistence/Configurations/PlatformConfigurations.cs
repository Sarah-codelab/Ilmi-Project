using Ilmi.Modules.Platform.Domain.Entities;
using Ilmi.Modules.Platform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ilmi.Modules.Platform.Infrastructure.Persistence.Configurations;

/// <summary>platform.system_settings. updated_by_user_id is a logical reference to users.users.id: no foreign key.</summary>
public sealed class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    private static readonly DateTime SeedTime = new(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<SystemSetting> b)
    {
        b.ToTable("system_settings", t => t.HasCheckConstraint("ck_system_settings_value_type", SqlChecks.In<SettingValueType>("value_type")));
        b.HasKey(x => x.SettingKey);
        b.Property(x => x.SettingKey).HasMaxLength(100).IsUnicode(false).ValueGeneratedNever();
        b.Property(x => x.SettingValue).HasMaxLength(500).IsRequired();
        b.Property(x => x.ValueType).HasConversion<string>().HasMaxLength(10).IsUnicode(false).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedOn).HasColumnName("updated_at").HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedBy).HasColumnName("updated_by_user_id");
        b.Property(x => x.RowVersion).IsRowVersion();

        // Only the values the specification and the existing Users & Identity security options state.
        b.HasData(
            S("otp.expiry_seconds", "180", SettingValueType.Duration, "How long an OTP code is valid, in seconds"),
            S("otp.max_resends", "3", SettingValueType.Int, "How many times an OTP code may be resent"),
            S("otp.lock_minutes", "10", SettingValueType.Duration, "Lock time after too many wrong OTP codes, in minutes"),
            S("login.max_failures", "5", SettingValueType.Int, "Wrong passwords in a row before the account is locked"),
            S("login.lock_minutes", "10", SettingValueType.Duration, "Account lock time after too many wrong passwords, in minutes"),
            S("session.web_timeout_seconds", "31536000", SettingValueType.Duration, "Sliding session lifetime on the web, in seconds (default one year)"),
            S("session.mobile_timeout_seconds", "31536000", SettingValueType.Duration, "Sliding session lifetime on mobile, in seconds (default one year)"),
            S("add_dependent.lock_minutes", "10", SettingValueType.Duration, "Lock time after too many failed Add Dependent attempts, in minutes"),
            S("account.pending_activation_minutes", "10", SettingValueType.Duration, "Minutes a dependent account may stay in PendingActivation"));
    }

    private static SystemSetting S(string key, string value, SettingValueType type, string description) => new(key, value, type, description, SeedTime);
}

/// <summary>platform.country_calling_codes. Seeded from <see cref="CountryCallingCodeSeed"/> (all countries and territories, shared codes included).</summary>
public sealed class CountryCallingCodeConfiguration : IEntityTypeConfiguration<CountryCallingCode>
{
    public void Configure(EntityTypeBuilder<CountryCallingCode> b)
    {
        b.ToTable("country_calling_codes", t => t.HasCheckConstraint("ck_country_calling_codes_length", "[min_length] <= [max_length]"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.NameEn).HasMaxLength(100).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(100).IsRequired();
        b.Property(x => x.CallingCode).HasMaxLength(5).IsUnicode(false).IsRequired();
        b.Property(x => x.Example).HasMaxLength(20).IsUnicode(false);
        b.HasIndex(x => x.NameEn).IsUnique().HasDatabaseName("ux_country_calling_codes_name_en");
        b.HasIndex(x => x.IsDefault).IsUnique().HasFilter("[is_default] = 1").HasDatabaseName("ux_country_calling_codes_default");
        b.HasData(CountryCallingCodeSeed.All);
    }
}

/// <summary>
/// platform.attachments (design revision 3, specs/001-attachments). uploaded_by_user_id and deleted_by_user_id are logical
/// references to users.users.id: no foreign key across modules. The row is written once; the only later change is the soft delete.
/// </summary>
public sealed class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> b)
    {
        b.ToTable("attachments", t =>
        {
            t.HasCheckConstraint("ck_attachments_size_bytes", "[size_bytes] > 0");
            t.HasCheckConstraint("ck_attachments_soft_delete",
                "([is_deleted] = 0 AND [deleted_at] IS NULL AND [deleted_by_user_id] IS NULL) OR ([is_deleted] = 1 AND [deleted_at] IS NOT NULL)");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.OriginalFileName).HasMaxLength(Attachment.MaxFileNameLength).IsRequired();
        b.Property(x => x.StoredFileName).HasMaxLength(Attachment.MaxFileNameLength).IsRequired();
        b.Property(x => x.FileExtension).HasMaxLength(Attachment.MaxExtensionLength).IsUnicode(false).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(Attachment.MaxContentTypeLength).IsUnicode(false).IsRequired();
        b.Property(x => x.StoragePath).HasMaxLength(Attachment.MaxStoragePathLength).IsRequired();
        b.Property(x => x.Sha256).HasColumnType("binary(32)");
        b.Property(x => x.UploadedBy).HasColumnName("uploaded_by_user_id");
        b.Property(x => x.UploadedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.Property(x => x.DeletedBy).HasColumnName("deleted_by_user_id");

        b.HasIndex(x => x.StoragePath).IsUnique().HasDatabaseName("ux_attachments_storage_path");
        b.HasIndex(x => new { x.UploadedBy, x.UploadedAt }).IsDescending(false, true).HasDatabaseName("ix_attachments_uploaded_by_uploaded_at");
        b.HasIndex(x => x.Sha256).HasFilter("[sha256] IS NOT NULL").HasDatabaseName("ix_attachments_sha256");
        b.HasIndex(x => x.DeletedAt).HasFilter("[is_deleted] = 1").HasDatabaseName("ix_attachments_deleted_at");
    }
}
