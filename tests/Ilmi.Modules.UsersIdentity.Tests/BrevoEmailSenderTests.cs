using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ilmi.Modules.UsersIdentity.Application;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Application.Commands.Identity;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Infrastructure;
using Ilmi.Modules.UsersIdentity.Infrastructure.ExternalServices;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>Stands in for api.brevo.com: records every request and answers with the configured status and body, or throws.</summary>
public sealed class FakeBrevoHandler : HttpMessageHandler
{
    public List<(HttpRequestMessage Request, string Body)> Requests { get; } = [];
    public HttpStatusCode Status { get; set; } = HttpStatusCode.Created;
    public string ResponseBody { get; set; } = "{\"messageId\":\"<abc@smtp-relay.mailin.fr>\"}";
    public Exception? Throw { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Requests.Add((request, request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct)));
        if (Throw is not null) throw Throw;
        return new HttpResponseMessage(Status) { Content = new StringContent(ResponseBody, Encoding.UTF8, "application/json") };
    }
}

public class BrevoEmailSenderTests
{
    private const string Key = "xkeysib-test-key-0123456789";

    private static BrevoEmailOptions Options() => new() { ApiKey = Key, FromAddress = "no-reply@ilmi.example", FromName = "Ilmi" };

    private static BrevoIdentityEmailSender Sender(FakeBrevoHandler handler, BrevoEmailOptions? options = null) =>
        new(options ?? Options(), new HttpClient(handler));

    [Fact]
    public async Task An_otp_email_is_posted_to_brevo_for_exactly_the_recipient_it_was_given()
    {
        var handler = new FakeBrevoHandler();
        await Sender(handler).SendOtpAsync("sara@example.com", OtpPurpose.Login, "4821", TimeSpan.FromSeconds(180), default);

        var (request, body) = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.brevo.com/v3/smtp/email", request.RequestUri!.ToString());
        Assert.Equal(Key, Assert.Single(request.Headers.GetValues("api-key")));

        using var json = JsonDocument.Parse(body);
        var root = json.RootElement;
        Assert.Equal("no-reply@ilmi.example", root.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("Ilmi", root.GetProperty("sender").GetProperty("name").GetString());
        var to = Assert.Single(root.GetProperty("to").EnumerateArray().ToList());
        Assert.Equal("sara@example.com", to.GetProperty("email").GetString());      // the real recipient, untouched
        Assert.Contains("4821", root.GetProperty("textContent").GetString());
        Assert.Contains("4821", root.GetProperty("htmlContent").GetString());
        Assert.Contains("3 minutes", root.GetProperty("textContent").GetString());
        Assert.DoesNotContain("4821", root.GetProperty("subject").GetString());
    }

    [Fact]
    public async Task Each_email_goes_to_its_own_recipient_and_nothing_overrides_it()
    {
        var handler = new FakeBrevoHandler();
        var sender = Sender(handler);
        await sender.SendOtpAsync("a@example.com", OtpPurpose.Registration, "1111", TimeSpan.FromSeconds(180), default);
        await sender.SendOtpAsync("b@example.com", OtpPurpose.PasswordReset, "2222", TimeSpan.FromSeconds(180), default);
        await sender.SendGeneratedPasswordAsync("c@example.com", "Pw-123!", default);

        var recipients = handler.Requests.Select(r => JsonDocument.Parse(r.Body).RootElement.GetProperty("to")[0].GetProperty("email").GetString());
        Assert.Equal(["a@example.com", "b@example.com", "c@example.com"], recipients);
    }

    [Fact]
    public async Task The_generated_password_is_html_encoded_in_the_html_part_only()
    {
        var handler = new FakeBrevoHandler();
        await Sender(handler).SendGeneratedPasswordAsync("sara@example.com", "a<b>&c!", default);

        using var json = JsonDocument.Parse(handler.Requests.Single().Body);
        Assert.Contains("a<b>&c!", json.RootElement.GetProperty("textContent").GetString());
        Assert.Contains("a&lt;b&gt;&amp;c!", json.RootElement.GetProperty("htmlContent").GetString());
    }

    [Fact]
    public void Every_purpose_has_its_own_subject_and_never_leaks_the_code_into_it()
    {
        var subjects = Enum.GetValues<OtpPurpose>().Select(p => IdentityEmailContent.Otp(p, "9137", TimeSpan.FromSeconds(180)).Subject).ToList();
        Assert.Equal(subjects.Count, subjects.Distinct().Count());
        Assert.DoesNotContain(subjects, s => s.Contains("9137"));
    }

    [Theory]
    [InlineData(180, "3 minutes")]
    [InlineData(60, "1 minute")]
    [InlineData(90, "90 seconds")]
    public void The_lifetime_is_described_in_whole_minutes_when_possible(int seconds, string expected) =>
        Assert.Contains(expected, IdentityEmailContent.Otp(OtpPurpose.Login, "1234", TimeSpan.FromSeconds(seconds)).Text);

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "{\"code\":\"unauthorized\",\"message\":\"Key not found\"}")]
    [InlineData(HttpStatusCode.BadRequest, "{\"code\":\"invalid_parameter\",\"message\":\"sender is not valid\"}")]
    [InlineData(HttpStatusCode.TooManyRequests, "not json at all")]
    [InlineData(HttpStatusCode.InternalServerError, "")]
    public async Task A_brevo_rejection_is_an_integration_failure_that_never_exposes_the_code_the_key_or_the_recipient(HttpStatusCode status, string body)
    {
        var handler = new FakeBrevoHandler { Status = status, ResponseBody = body };

        var ex = await Assert.ThrowsAsync<ExternalIntegrationException>(() =>
            Sender(handler).SendOtpAsync("private.person@example.com", OtpPurpose.Registration, "7342", TimeSpan.FromSeconds(180), default));

        Assert.Equal("Email", ex.Integration);
        Assert.NotNull(ex.InnerException);                                          // the cause is kept for diagnosis
        Assert.Contains(((int)status).ToString(), ex.InnerException!.Message);
        foreach (var secret in new[] { "7342", Key, "private.person@example.com" })
        {
            Assert.DoesNotContain(secret, ex.ToString());
        }
    }

    [Fact]
    public async Task Brevos_own_error_text_is_kept_on_the_inner_exception_to_explain_the_failure()
    {
        var handler = new FakeBrevoHandler { Status = HttpStatusCode.BadRequest, ResponseBody = "{\"code\":\"invalid_parameter\",\"message\":\"sender is not valid\"}" };
        var ex = await Assert.ThrowsAsync<ExternalIntegrationException>(() =>
            Sender(handler).SendOtpAsync("a@example.com", OtpPurpose.Login, "1234", TimeSpan.FromSeconds(180), default));
        Assert.Contains("sender is not valid", ex.InnerException!.Message);
    }

    [Fact]
    public async Task A_network_failure_or_timeout_is_an_integration_failure()
    {
        foreach (Exception failure in new Exception[] { new HttpRequestException("connection refused"), new TaskCanceledException("timeout") })
        {
            var handler = new FakeBrevoHandler { Throw = failure };
            await Assert.ThrowsAsync<ExternalIntegrationException>(() =>
                Sender(handler).SendOtpAsync("a@example.com", OtpPurpose.Login, "1234", TimeSpan.FromSeconds(180), default));
        }
    }

    [Fact]
    public async Task A_cancelled_request_is_not_disguised_as_an_integration_failure()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var handler = new FakeBrevoHandler { Throw = new OperationCanceledException(cts.Token) };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Sender(handler).SendOtpAsync("a@example.com", OtpPurpose.Login, "1234", TimeSpan.FromSeconds(180), cts.Token));
    }
}

public class BrevoEmailConfigurationTests
{
    private static readonly IdentityCryptoOptions Crypto = new()
    {
        OtpHmacKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        PayloadEncryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
    };

    private static IIdentityEmailSender Resolve(BrevoEmailOptions? brevo)
    {
        var services = new ServiceCollection();
        services.AddUsersIdentityInfrastructure("Server=x", Crypto, new IdentitySecurityOptions(), brevo);
        return services.BuildServiceProvider().GetRequiredService<IIdentityEmailSender>();
    }

    [Fact]
    public void Without_an_api_key_the_module_keeps_the_placeholder_that_refuses_to_send()
    {
        Assert.IsType<UnconfiguredEmailSender>(Resolve(null));
        Assert.IsType<UnconfiguredEmailSender>(Resolve(new BrevoEmailOptions { ApiKey = "" }));      // the appsettings.json default
    }

    [Fact]
    public void With_an_api_key_the_brevo_sender_is_registered()
    {
        var sender = Resolve(new BrevoEmailOptions { ApiKey = "xkeysib-abc", FromAddress = "no-reply@ilmi.example" });
        Assert.IsType<BrevoIdentityEmailSender>(sender);
    }

    [Theory]
    [InlineData("", "FromAddress")]
    [InlineData("not-an-address", "FromAddress")]
    [InlineData("a b@example.com", "FromAddress")]
    public void An_unusable_sender_address_stops_the_host_at_startup(string from, string expected)
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Resolve(new BrevoEmailOptions { ApiKey = "xkeysib-abc", FromAddress = from }));
        Assert.Contains(expected, ex.Message);
    }

    [Fact]
    public void A_pasted_key_with_a_line_break_a_non_https_url_or_a_bad_timeout_stops_the_host()
    {
        Assert.Contains("ApiKey", Assert.Throws<InvalidOperationException>(() =>
            Resolve(new BrevoEmailOptions { ApiKey = "xkeysib-abc\n", FromAddress = "no-reply@ilmi.example" })).Message);
        Assert.Contains("BaseUrl", Assert.Throws<InvalidOperationException>(() =>
            Resolve(new BrevoEmailOptions { ApiKey = "xkeysib-abc", FromAddress = "no-reply@ilmi.example", BaseUrl = "http://api.brevo.com/v3" })).Message);
        Assert.Contains("TimeoutSeconds", Assert.Throws<InvalidOperationException>(() =>
            Resolve(new BrevoEmailOptions { ApiKey = "xkeysib-abc", FromAddress = "no-reply@ilmi.example", TimeoutSeconds = 0 })).Message);
    }

    [Fact]
    public void A_value_pasted_with_its_placeholder_is_named_as_such_and_never_echoed()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            Resolve(new BrevoEmailOptions { ApiKey = "<xkeysib-...>", FromAddress = "<the verified sender>" }));
        Assert.Contains("FromAddress still contains placeholder", ex.Message);
        Assert.Contains("ApiKey still contains placeholder", ex.Message);
        Assert.DoesNotContain("the verified sender", ex.Message);
        Assert.DoesNotContain("xkeysib-...", ex.Message);
    }

    [Fact]
    public void The_startup_error_never_contains_the_api_key()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            Resolve(new BrevoEmailOptions { ApiKey = "xkeysib-SECRET-VALUE", FromAddress = "bad" }));
        Assert.DoesNotContain("SECRET-VALUE", ex.ToString());
    }
}

/// <summary>Proves, with the real flows, that each OTP email is addressed to the address the flow supplies.</summary>
[Collection("sql")]
public class OtpRecipientFlowTests(SqlServerFixture db)
{
    [Fact]
    public async Task Registration_sends_the_code_to_the_email_in_the_request()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm(email: "  Sara.Alharbi@Example.com ");
        Assert.True((await app.Send(form)).IsSuccess);
        Assert.Equal("Sara.Alharbi@Example.com", app.Email.LastOtpRecipient);          // trimmed, otherwise as typed
        Assert.Equal(OtpPurpose.Registration, app.Email.LastOtpPurpose);
    }

    [Fact]
    public async Task Registration_then_the_generated_password_go_to_the_registered_address()
    {
        await using var app = new TestApp(db);
        var (_, email, _) = await app.RegisterAsync();
        Assert.Equal(email, app.Email.LastPasswordRecipient);
    }

    [Fact]
    public async Task Login_and_password_reset_send_the_code_to_the_account_email_and_resend_to_the_same_address()
    {
        await using var app = new TestApp(db);
        var (_, email, password) = await app.RegisterAsync();

        Assert.True((await app.Send(new LoginWithPasswordCommand(email, password))).IsSuccess);
        Assert.Equal(OtpPurpose.Login, app.Email.LastOtpPurpose);
        Assert.Equal(email, app.Email.LastOtpRecipient, ignoreCase: true);

        app.Clock.Advance(TimeSpan.FromSeconds(61));
        Assert.True((await app.Send(new ResendOtpCommand(OtpPurpose.Login, email))).IsSuccess);
        Assert.Equal(email, app.Email.LastOtpRecipient, ignoreCase: true);

        app.Clock.Advance(TimeSpan.FromSeconds(61));
        Assert.True((await app.Send(new RequestPasswordResetCommand(email))).IsSuccess);
        Assert.Equal(OtpPurpose.PasswordReset, app.Email.LastOtpPurpose);
        Assert.Equal(email, app.Email.LastOtpRecipient, ignoreCase: true);
    }
}
