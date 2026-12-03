using System.Net;
using Ilmi.Modules.UsersIdentity.Domain.Enums;

namespace Ilmi.Modules.UsersIdentity.Infrastructure.ExternalServices;

/// <summary>Subject and bodies of one email. Wording lives here, apart from the OTP rules.</summary>
public sealed record EmailContent(string Subject, string Text, string Html);

/// <summary>Builds the emails the module sends. Codes and passwords appear only in the message body, never in a log or an exception.</summary>
public static class IdentityEmailContent
{
    public static EmailContent Otp(OtpPurpose purpose, string code, TimeSpan lifetime)
    {
        var (subject, intro) = purpose switch
        {
            OtpPurpose.Registration => ("Confirm your email for Ilmi", "Use this code to confirm your email address and finish creating your Ilmi account."),
            OtpPurpose.Login => ("Your Ilmi sign-in code", "Use this code to sign in to Ilmi."),
            OtpPurpose.PasswordReset => ("Reset your Ilmi password", "Use this code to reset your Ilmi password."),
            OtpPurpose.DependentCreation => ("Confirm adding a dependent on Ilmi", "Use this code to confirm adding a dependent to your Ilmi account."),
            OtpPurpose.EmailChange => ("Confirm your new email for Ilmi", "Use this code to confirm your new email address for Ilmi."),
            _ => ("Your Ilmi verification code", "Use this code to verify your request.")
        };
        var expires = Describe(lifetime);
        var text = $"{intro}\n\nVerification code: {code}\n\nThe code expires in {expires}. If you did not request it, ignore this email. Never share this code with anyone.";
        var html = $"<p>{Enc(intro)}</p><p style=\"font-size:24px;letter-spacing:4px\"><strong>{Enc(code)}</strong></p>" +
                   $"<p>The code expires in {Enc(expires)}. If you did not request it, ignore this email. Never share this code with anyone.</p>";
        return new EmailContent(subject, text, html);
    }

    public static EmailContent GeneratedPassword(string password)
    {
        const string intro = "Your Ilmi account has been created. Use this password to sign in.";
        const string outro = "Keep it private. You can change it after you sign in.";
        return new EmailContent("Your Ilmi account password",
            $"{intro}\n\nPassword: {password}\n\n{outro}",
            $"<p>{intro}</p><p><strong>{Enc(password)}</strong></p><p>{outro}</p>");
    }

    private static string Describe(TimeSpan lifetime) =>
        lifetime.TotalSeconds % 60 == 0
            ? (lifetime.TotalMinutes == 1 ? "1 minute" : $"{lifetime.TotalMinutes:0} minutes")
            : $"{lifetime.TotalSeconds:0} seconds";

    private static string Enc(string value) => WebUtility.HtmlEncode(value);
}
