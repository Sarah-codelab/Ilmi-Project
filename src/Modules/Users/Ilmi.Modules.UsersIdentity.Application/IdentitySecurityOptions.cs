namespace Ilmi.Modules.UsersIdentity.Application;

/// <summary>
/// Security and timing values. Defaults are the SRS / confirmed values. They mirror the future Platform system_settings
/// (configurable without redeployment); until the Platform module exists they are read from configuration.
/// </summary>
public sealed class IdentitySecurityOptions
{
    public int OtpLength { get; set; } = 4;
    public int OtpExpirySeconds { get; set; } = 180;
    /// <summary>Failed verifications that lock a scope.</summary>
    public int OtpMaxAttempts { get; set; } = 5;
    public int OtpLockMinutes { get; set; } = 10;
    public int OtpMaxResends { get; set; } = 3;
    /// <summary>Minimum seconds between two codes sent for the same email and purpose (issue or resend). 0 disables the cooldown.</summary>
    public int OtpResendCooldownSeconds { get; set; } = 60;
    /// <summary>Most codes that may be sent to one email address (all purposes together) within <see cref="OtpRequestWindowMinutes"/>.</summary>
    public int OtpMaxRequests { get; set; } = 5;
    public int OtpRequestWindowMinutes { get; set; } = 10;
    public int LoginMaxFailures { get; set; } = 5;
    public int LoginLockMinutes { get; set; } = 10;
    public int MinPasswordLength { get; set; } = 12;
    public int SelfRegistrationMinimumAge { get; set; } = 13;
    /// <summary>Confirmed: 10 minutes.</summary>
    public int PendingActivationMinutes { get; set; } = 10;
    /// <summary>Confirmed: 10 minutes.</summary>
    public int AddDependentLockMinutes { get; set; } = 10;
    /// <summary>OPEN business decision. Null = not decided: failures are counted but never trigger an automatic lock.</summary>
    public int? AddDependentMaxFailedAttempts { get; set; }
    /// <summary>Lifetime of a Quick Login challenge. Not specified by the requirements; short by design.</summary>
    public int QuickLoginChallengeSeconds { get; set; } = 60;
    /// <summary>Sliding session lifetimes (platform settings session.web_timeout_seconds / session.mobile_timeout_seconds). Default: one year.</summary>
    public int SessionWebTimeoutSeconds { get; set; } = 31536000;
    public int SessionMobileTimeoutSeconds { get; set; } = 31536000;
    /// <summary>Version of the terms and conditions the user accepts at registration (G15).</summary>
    public string TermsVersion { get; set; } = "1.0";

    public TimeSpan OtpResendCooldown => TimeSpan.FromSeconds(OtpResendCooldownSeconds);
    public TimeSpan OtpRequestWindow => TimeSpan.FromMinutes(OtpRequestWindowMinutes);
    public TimeSpan OtpLifetime => TimeSpan.FromSeconds(OtpExpirySeconds);
    public TimeSpan SessionTimeout(Domain.Enums.ClientType client) =>
        TimeSpan.FromSeconds(client == Domain.Enums.ClientType.Web ? SessionWebTimeoutSeconds : SessionMobileTimeoutSeconds);

    /// <summary>Fails fast at startup when an OTP value is unusable. Throws one exception that lists every problem.</summary>
    public void ValidateOtp()
    {
        var problems = new List<string>();
        void Range(string name, int value, int min, int max)
        {
            if (value < min || value > max) problems.Add($"UsersIdentity:Security:{name} must be between {min} and {max} (was {value}).");
        }
        Range(nameof(OtpLength), OtpLength, 4, 9);                       // 10^9 is the largest bound the code generator supports
        Range(nameof(OtpExpirySeconds), OtpExpirySeconds, 30, 3600);
        Range(nameof(OtpMaxAttempts), OtpMaxAttempts, 1, 100);           // counters are stored in a byte
        Range(nameof(OtpLockMinutes), OtpLockMinutes, 1, 1440);
        Range(nameof(OtpMaxResends), OtpMaxResends, 0, 100);
        Range(nameof(OtpResendCooldownSeconds), OtpResendCooldownSeconds, 0, OtpExpirySeconds);
        Range(nameof(OtpMaxRequests), OtpMaxRequests, 1, 1000);
        Range(nameof(OtpRequestWindowMinutes), OtpRequestWindowMinutes, 1, 1440);
        if (problems.Count > 0) throw new InvalidOperationException("Invalid OTP configuration. " + string.Join(" ", problems));
    }
}
