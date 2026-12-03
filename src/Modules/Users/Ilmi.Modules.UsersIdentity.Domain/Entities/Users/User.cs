using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Domain.Rules;
using Ilmi.Modules.UsersIdentity.Domain.ValueObjects;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.UsersIdentity.Domain.Entities;

/// <summary>Data needed to create an External account (self registration or dependent).</summary>
/// <param name="MobileCountryId">Id in platform.country_calling_codes (logical reference).</param>
/// <param name="MobileCallingCode">The country's calling code, for example +966. Used to build the E.164 number; not stored on its own.</param>
/// <param name="TermsAcceptedBy">The user themself (null) or the Parent who created the dependent.</param>
public sealed record NewExternalUser(
    string FirstName, string LastName, string Email, short MobileCountryId, string MobileCallingCode, string MobileNationalNumber,
    DateOnly DateOfBirth, Gender? Gender, bool NewsletterOptIn, string QrCode, short? AvatarId,
    string TermsVersion, DateTime TermsAcceptedAt, Language Language, Guid? TermsAcceptedBy = null, bool MarketingEmailsOptIn = false);

/// <summary>
/// The user account of the domain (users.users). It is a plain class: it knows nothing about ASP.NET Core Identity. The Infrastructure
/// layer maps it onto the Identity users table (<c>users.users</c>), where it shares one row with Identity's own user entity (table splitting).
/// Passwords, lockout and external logins are Identity concerns handled behind <c>IUserAccountManager</c>.
/// UserType, LifeStage and Rule are three separate concepts: UserType = External/Internal (users.user_type), LifeStage = age group
/// (External profile only), Rule = business category (UserRuleAssignment). AccountStatus (lifecycle) and IsActive (administrative gate) are independent.
/// The mobile number is NOT here: External users keep it on their profile, Internal users on internal_users.
/// </summary>
public sealed class User : IAuditable
{
    private readonly List<UserRuleHistory> _ruleHistory = [];

    private User() { }

    public Guid Id { get; private set; }
    public UserType UserType { get; private set; }
    public string FirstName { get; private set; } = "";
    public string LastName { get; private set; } = "";
    /// <summary>The login identifier (email only), as entered.</summary>
    public string Email { get; private set; } = "";
    public string NormalizedEmail { get; private set; } = "";
    public AccountStatus AccountStatus { get; private set; }
    /// <summary>Deadline of the PendingActivation window. Required while PendingActivation, null otherwise.</summary>
    public DateTime? ActivationExpiresAt { get; private set; }
    /// <summary>Administrative access gate. Separate from <see cref="AccountStatus"/>.</summary>
    public bool IsActive { get; private set; } = true;
    /// <summary>When the password was last set. Null for social-only accounts.</summary>
    public DateTime? PasswordChangedAt { get; private set; }

    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    /// <summary>Maintained automatically by the persistence interceptor whenever the user (or its profile) is modified.</summary>
    public DateTime UpdatedOn { get; set; }
    public Guid? UpdatedBy { get; set; }
    public byte[] RowVersion { get; private set; } = [];

    public ExternalUser? ExternalUser { get; private set; }
    public InternalUser? InternalUser { get; private set; }
    public UserSettings? Settings { get; private set; }
    /// <summary>The one current Rule (users.user_rule_assignments is keyed by user_id).</summary>
    public UserRuleAssignment? CurrentRule { get; private set; }
    public IReadOnlyCollection<UserRuleAssignment> RuleAssignments => CurrentRule is null ? [] : [CurrentRule];
    public IReadOnlyCollection<UserRuleHistory> RuleHistory => _ruleHistory;

    // ---- read-only views of the profile tables (not mapped)
    public IReadOnlyCollection<UserAccessibilityNeed> AccessibilityNeeds => ExternalUser?.AccessibilityNeeds ?? [];
    public DateOnly? DateOfBirth => ExternalUser?.DateOfBirth ?? InternalUser?.DateOfBirth;
    public Gender? Gender => ExternalUser?.Gender;
    public LifeStage? LifeStage => ExternalUser?.LifeStage;
    public string? QrCode => ExternalUser?.QrCode;
    public short? AvatarId => ExternalUser?.AvatarId ?? InternalUser?.AvatarId;
    public string? MobileE164 => ExternalUser?.MobileE164 ?? InternalUser?.MobilePhone;

    public bool IsExternal => UserType == UserType.External;

    /// <summary>A user may sign in only when the administrative gate is open AND the lifecycle status is Active.</summary>
    public bool CanSignIn => IsActive && AccountStatus == AccountStatus.Active;

    // ---------------------------------------------------------------- creation
    public static Result<User> CreateExternal(NewExternalUser d, DateOnly today, DateTime now, TimeSpan? pendingActivationWindow = null)
    {
        if (!IsName(d.FirstName)) return UserErrors.FirstNameRequired;
        if (!IsName(d.LastName)) return UserErrors.LastNameRequired;
        if (!EmailAddress.IsValid(d.Email)) return UserErrors.EmailInvalid;
        if (!IsMobile(d.MobileCallingCode, d.MobileNationalNumber)) return UserErrors.MobileInvalid;
        if (d.DateOfBirth > today) return UserErrors.DateOfBirthInvalid;
        var stage = AgeBands.Classify(d.DateOfBirth, today);
        if (stage is null) return UserErrors.BelowMinimumAge;
        if (!Domain.ValueObjects.QrCode.IsValid(d.QrCode)) return UserErrors.QrCodeInvalid;

        var user = NewAccount(UserType.External, d.FirstName, d.LastName, d.Email, now);
        user.AccountStatus = pendingActivationWindow is null ? AccountStatus.Active : AccountStatus.PendingActivation;
        user.ActivationExpiresAt = pendingActivationWindow is null ? null : now + pendingActivationWindow.Value;
        user.ExternalUser = ExternalUser.Create(user.Id, d, stage.Value, d.MobileCallingCode.Trim() + d.MobileNationalNumber.Trim(), now);
        user.Settings = UserSettings.CreateDefault(user.Id, d.Language, now, d.NewsletterOptIn, d.MarketingEmailsOptIn);
        user.AssignRule(RuleIds.ForLifeStage(stage.Value), RuleChangeReason.Registered, now, null, null);
        return user;
    }

    /// <summary>
    /// Internal accounts have no life stage. Their optional staff-specific data (E.164 mobile phone, avatar, date of birth) goes to
    /// <c>internal_users</c>; name, email, password and status stay on the shared account.
    /// </summary>
    public static Result<User> CreateInternal(string firstName, string lastName, string email, Language language, DateTime now,
        string? mobilePhone = null, DateOnly? dateOfBirth = null, short? avatarId = null)
    {
        if (!IsName(firstName)) return UserErrors.FirstNameRequired;
        if (!IsName(lastName)) return UserErrors.LastNameRequired;
        if (!EmailAddress.IsValid(email)) return UserErrors.EmailInvalid;
        if (mobilePhone is not null && !IsE164(mobilePhone)) return UserErrors.MobileInvalid;

        var user = NewAccount(UserType.Internal, firstName, lastName, email, now);
        user.AccountStatus = AccountStatus.Active;
        user.InternalUser = InternalUser.Create(user.Id, mobilePhone?.Trim(), avatarId, dateOfBirth, now);
        user.Settings = UserSettings.CreateDefault(user.Id, language, now);
        return user;
    }

    private static User NewAccount(UserType type, string firstName, string lastName, string email, DateTime now) => new()
    {
        Id = SequentialGuid.Create(),
        UserType = type,
        FirstName = firstName.Trim(),
        LastName = lastName.Trim(),
        Email = email.Trim(),
        NormalizedEmail = EmailAddress.Normalize(email),
        CreatedAt = now,
        UpdatedOn = now
    };

    // ---------------------------------------------------------------- profile
    public Result Rename(string firstName, string lastName)
    {
        if (!IsName(firstName)) return UserErrors.FirstNameRequired;
        if (!IsName(lastName)) return UserErrors.LastNameRequired;
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        return Result.Success();
    }

    public Result UpdateExternalProfile(string firstName, string lastName, Gender? gender, short? avatarId)
    {
        if (ExternalUser is null) return UserErrors.ExternalOnly;
        var renamed = Rename(firstName, lastName);
        if (renamed.IsFailure) return renamed;
        ExternalUser.UpdatePreferences(gender, avatarId);
        return Result.Success();
    }

    public Result ReplaceAccessibilityNeeds(IReadOnlyCollection<short> disabilityTypeIds, DateTime now)
    {
        if (ExternalUser is null) return UserErrors.ExternalOnly;
        if (disabilityTypeIds.Distinct().Count() != disabilityTypeIds.Count) return UserErrors.DuplicateDisabilityType;
        ExternalUser.ReplaceNeeds(disabilityTypeIds, now);
        return Result.Success();
    }

    /// <summary>Records that the password was (re)set. Called by the account manager.</summary>
    public void RecordPasswordChanged(DateTime now) => PasswordChangedAt = now;

    // ---------------------------------------------------------------- lifecycle (only transitions the SRS defines)
    /// <summary>PendingActivation -> Active, within the activation window.</summary>
    public Result ActivatePendingAccount(DateTime now)
    {
        if (AccountStatus != AccountStatus.PendingActivation) return UserErrors.NotPendingActivation;
        if (ActivationExpiresAt is { } expires && now > expires) return UserErrors.ActivationExpired;
        AccountStatus = AccountStatus.Active;
        ActivationExpiresAt = null;
        return Result.Success();
    }

    /// <summary>Accounts are deactivated, never hard-deleted. Reactivation is not defined by the requirements and is not offered.</summary>
    public void Deactivate()
    {
        AccountStatus = AccountStatus.Deactivated;
        ActivationExpiresAt = null;
    }

    public void SetAdministrativeAccess(bool isActive) => IsActive = isActive;

    // ---------------------------------------------------------------- Rules (one CURRENT Rule per user; every change is recorded)
    public Result AssignRule(short ruleId, RuleChangeReason reason, DateTime now, Guid? changedBy, Guid? relatedFamilyLinkId)
    {
        if (CurrentRule is not null) return UserErrors.RuleAlreadyAssigned;
        CurrentRule = new UserRuleAssignment(Id, ruleId, now, changedBy);
        _ruleHistory.Add(UserRuleHistory.Record(Id, null, ruleId, reason, now, changedBy, relatedFamilyLinkId));
        return Result.Success();
    }

    /// <summary>Swaps the current Rule for another and records the change.</summary>
    public Result ReplaceRule(short fromRuleId, short toRuleId, RuleChangeReason reason, DateTime now, Guid? changedBy, Guid? relatedFamilyLinkId)
    {
        var current = CurrentRule is { } c && c.RuleId == fromRuleId ? c : null;
        if (current is null) return UserErrors.RuleNotAssigned;
        if (fromRuleId == toRuleId) return UserErrors.RuleAlreadyAssigned;
        current.Reassign(toRuleId, now, changedBy);
        _ruleHistory.Add(UserRuleHistory.Record(Id, fromRuleId, toRuleId, reason, now, changedBy, relatedFamilyLinkId));
        return Result.Success();
    }

    public bool HasRule(short ruleId) => CurrentRule?.RuleId == ruleId;

    /// <summary>Arabic or English letters and spaces only (G13), at most 250 characters. Public so the registration form can apply the same rule up front.</summary>
    public static bool IsName(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= 250 &&
        value.Trim().All(c => c == ' ' || (c is >= 'A' and <= 'Z') || (c is >= 'a' and <= 'z') || (c is >= 'ء' and <= 'ي'));

    private static bool IsMobile(string? callingCode, string? number) =>
        callingCode is { Length: >= 2 and <= 5 } && callingCode[0] == '+' && callingCode.Skip(1).All(char.IsAsciiDigit) &&
        number is { Length: >= 4 and <= 15 } && number.All(char.IsAsciiDigit) && callingCode.Length - 1 + number.Length <= 15;

    private static bool IsE164(string? value) =>
        value is { Length: >= 5 and <= 16 } && value[0] == '+' && value.Skip(1).All(char.IsAsciiDigit);
}
