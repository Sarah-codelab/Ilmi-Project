using System.Runtime.CompilerServices;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>
/// Tests that start the real API host must not depend on the developer's machine. The host reads user-secrets in Development, so a
/// developer's Brevo key would make a test send real email, and a half-filled one would stop the host. Environment variables
/// override user-secrets, so the Brevo settings are pinned to "not configured" once for the whole test assembly.
/// </summary>
internal static class HermeticHost
{
    [ModuleInitializer]
    internal static void PinEmailToUnconfigured()
    {
        Environment.SetEnvironmentVariable("UsersIdentity__Email__Brevo__ApiKey", "");
        Environment.SetEnvironmentVariable("UsersIdentity__Email__Brevo__FromAddress", "");
    }
}
