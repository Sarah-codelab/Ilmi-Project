using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Ilmi.Modules.UsersIdentity.Infrastructure.ExternalServices;

/// <summary>
/// Brevo transactional email (<c>UsersIdentity:Email:Brevo</c>). <see cref="ApiKey"/> is a secret (user-secrets or the environment
/// variable <c>UsersIdentity__Email__Brevo__ApiKey</c>), never a committed file. An empty <see cref="ApiKey"/> means "not configured":
/// the module then keeps <c>UnconfiguredEmailSender</c> (HTTP 503). <see cref="FromAddress"/> must be a sender that is verified in
/// Brevo (a single sender or an authenticated domain), otherwise Brevo rejects every message.
/// </summary>
public sealed class BrevoEmailOptions
{
    public string? ApiKey { get; set; }
    public string? FromAddress { get; set; }
    public string FromName { get; set; } = "Ilmi";
    public string BaseUrl { get; set; } = "https://api.brevo.com/v3";
    public int TimeoutSeconds { get; set; } = 30;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);

    /// <summary>Fails fast at startup, naming the setting. The error never contains the key.</summary>
    internal void Validate()
    {
        var problems = new List<string>();
        // A value copied from instructions with its <placeholder> still in it is the commonest mistake; say so (never print the value).
        if (FromAddress is not null && (FromAddress.Contains('<') || FromAddress.Contains('>')))
            problems.Add("FromAddress still contains placeholder text in <angle brackets>; replace it with the real sender address that is verified in Brevo.");
        else if (string.IsNullOrWhiteSpace(FromAddress) || !FromAddress.Contains('@') || FromAddress.EndsWith('@') || FromAddress.Any(char.IsWhiteSpace))
            problems.Add("FromAddress must be a valid email address that is verified as a sender in Brevo.");
        if (ApiKey!.Contains('<') || ApiKey.Contains('>'))
            problems.Add("ApiKey still contains placeholder text in <angle brackets>; replace it with the real API key from Brevo (it starts with xkeysib-).");
        else if (ApiKey.Any(char.IsWhiteSpace)) problems.Add("ApiKey must not contain spaces or line breaks (check the pasted value).");
        if (!Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) problems.Add("BaseUrl must be an https URL.");
        if (TimeoutSeconds is < 1 or > 300) problems.Add("TimeoutSeconds must be between 1 and 300.");
        if (problems.Count > 0)
            throw new InvalidOperationException("Invalid email configuration (UsersIdentity:Email:Brevo). " + string.Join(" ", problems));
    }
}

/// <summary>
/// Sends the module's emails through the Brevo transactional API (<c>POST /smtp/email</c>) behind <see cref="IIdentityEmailSender"/>.
/// The message goes to exactly the address the calling flow passes in: nothing here chooses, rewrites or overrides a recipient.
/// A delivery failure is raised as <see cref="ExternalIntegrationException"/> (HTTP 503) so a code that was never sent is not
/// reported as sent. The code, the password, the recipient and the API key are never logged or put in an exception.
/// The Notifications module is expected to take over delivery (outbox) later by registering its own <see cref="IIdentityEmailSender"/>.
/// </summary>
public sealed class BrevoIdentityEmailSender : IIdentityEmailSender
{
    private readonly BrevoEmailOptions _options;
    private readonly HttpClient _http;
    private readonly ILogger? _logger;

    /// <param name="http">A long-lived client (the sender is a singleton). Tests pass a client with a fake handler.</param>
    public BrevoIdentityEmailSender(BrevoEmailOptions options, HttpClient http, ILogger? logger = null)
    {
        _options = options;
        _http = http;
        _logger = logger;
        _http.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
        _http.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        _http.DefaultRequestHeaders.Remove("api-key");
        _http.DefaultRequestHeaders.Add("api-key", options.ApiKey);
        _http.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
    }

    public Task SendOtpAsync(string email, OtpPurpose purpose, string code, TimeSpan lifetime, CancellationToken ct) =>
        SendAsync(email, IdentityEmailContent.Otp(purpose, code, lifetime), ct);

    public Task SendGeneratedPasswordAsync(string email, string password, CancellationToken ct) =>
        SendAsync(email, IdentityEmailContent.GeneratedPassword(password), ct);

    private sealed record Party(
        [property: JsonPropertyName("email")] string Email,
        [property: JsonPropertyName("name")] string? Name = null);

    private sealed record Message(
        [property: JsonPropertyName("sender")] Party Sender,
        [property: JsonPropertyName("to")] Party[] To,
        [property: JsonPropertyName("subject")] string Subject,
        [property: JsonPropertyName("htmlContent")] string HtmlContent,
        [property: JsonPropertyName("textContent")] string TextContent);

    private sealed record BrevoError(
        [property: JsonPropertyName("code")] string? Code,
        [property: JsonPropertyName("message")] string? Message);

    private async Task SendAsync(string to, EmailContent content, CancellationToken ct)
    {
        var message = new Message(new Party(_options.FromAddress!, _options.FromName), [new Party(to)], content.Subject, content.Html, content.Text);
        try
        {
            using var response = await _http.PostAsJsonAsync("smtp/email", message, ct);
            if (response.IsSuccessStatusCode) return;

            // Brevo's own error code and message ("unauthorized", "sender not valid", ...) say what is wrong; they never echo the body.
            var error = await ReadErrorAsync(response, ct);
            _logger?.LogWarning("Brevo rejected an email: HTTP {Status}, code {Code}, message {Message}", (int)response.StatusCode, error?.Code, error?.Message);
            throw new HttpRequestException($"Brevo answered HTTP {(int)response.StatusCode} ({error?.Code}): {error?.Message}");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            if (ex is not HttpRequestException) _logger?.LogWarning("Sending an email through Brevo failed: {Type}", ex.GetType().Name);
            // The message is generic on purpose; the cause stays on InnerException.
            throw new ExternalIntegrationException("Email", "The email could not be sent. Try again later.", ex);
        }
    }

    private static async Task<BrevoError?> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try { return await response.Content.ReadFromJsonAsync<BrevoError>(ct); }
        catch (Exception ex) when (ex is JsonException or NotSupportedException) { return null; }
    }
}
