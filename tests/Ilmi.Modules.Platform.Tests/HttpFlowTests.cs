using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ilmi.Modules.Platform.Application;
using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Contracts.Dtos;
using Ilmi.Modules.Platform.Contracts.Services;
using Ilmi.Modules.Platform.Infrastructure.ExternalServices;
using Ilmi.Modules.Platform.Presentation.Controllers;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ilmi.Modules.Platform.Tests;

/// <summary>Captures the emailed codes and passwords, so the tests can sign in through the real Users &amp; Identity flow.</summary>
public sealed class RecordingEmailSender : IIdentityEmailSender
{
    public string? LastOtp { get; private set; }
    public string? LastPassword { get; private set; }
    public Task SendOtpAsync(string email, OtpPurpose purpose, string code, TimeSpan lifetime, CancellationToken ct) { LastOtp = code; return Task.CompletedTask; }
    public Task SendGeneratedPasswordAsync(string email, string password, CancellationToken ct) { LastPassword = password; return Task.CompletedTask; }
}

/// <summary>The country catalogue is not seeded yet: country 1 stands for +966 with 9 digits.</summary>
public sealed class FakeCountryDirectory : ICountryDirectory
{
    public Task<CountryCallingCodeDto?> FindAsync(short countryId, CancellationToken ct = default) =>
        Task.FromResult<CountryCallingCodeDto?>(countryId == 1 ? new(1, "+966", 9, 9, true) : null);
}

/// <summary>
/// Drives the real API host over HTTP (Development environment, so files go to a local temp folder) against a real database.
/// Sessions come from the real register + login flow of Users &amp; Identity.
/// </summary>
[Collection("sql")]
public class AttachmentHttpTests(SqlServerFixture db) : IDisposable
{
    private readonly string _storageRoot = Path.Combine(Path.GetTempPath(), "ilmi-http-tests", Guid.NewGuid().ToString("N"));
    private readonly RecordingEmailSender _email = new();

    private WebApplicationFactory<Program> Factory(Action<IServiceCollection>? services = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:UsersIdentity", db.ConnectionString);
            b.UseSetting("Attachments:LocalStorage:RootPath", _storageRoot);
            b.ConfigureTestServices(s =>
            {
                s.AddSingleton<ICountryDirectory>(new FakeCountryDirectory());
                s.AddSingleton<IIdentityEmailSender>(_email);
                services?.Invoke(s);
            });
        });

    private static async Task<JsonElement> Json(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();
    private static async Task<string?> Code(HttpResponseMessage response) => (await Json(response)).GetProperty("code").GetString();

    private static MultipartFormDataContent FileForm(byte[] bytes, string name = "report.pdf", string contentType = "application/pdf")
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        return new MultipartFormDataContent { { file, "file", name } };
    }

    /// <summary>Registers a new user and signs in (email OTP), through the real endpoints. Returns a client carrying the session.</summary>
    private async Task<HttpClient> SignedInClient(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient();
        var email = $"user-{Guid.NewGuid():N}@example.com";
        var mobile = "5" + Random.Shared.Next(10_000_000, 99_999_999);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/register/request", new
        {
            firstName = "Sara", lastName = "Test", email, mobileCountryId = 1, mobileNationalNumber = mobile,
            dateOfBirth = "1990-05-20", language = "en", acceptedTerms = true
        })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/auth/register/verify", new { email, code = _email.LastOtp })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { email, password = _email.LastPassword })).StatusCode);
        var otp = await client.PostAsJsonAsync("/api/auth/login/verify-otp", new { email, code = _email.LastOtp, clientType = "Web" });
        Assert.Equal(HttpStatusCode.OK, otp.StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await Json(otp)).GetProperty("token").GetString());
        return client;
    }

    [Fact]
    public async Task Every_endpoint_answers_401_without_a_valid_session()
    {
        await using var factory = Factory();
        var client = factory.CreateClient();
        var id = Guid.NewGuid();
        foreach (var forged in new[] { false, true })
        {
            if (forged) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "forged-token");
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/attachments", FileForm(Bytes.Of(10)))).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/attachments/{id}")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/attachments/{id}/content")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync($"/api/attachments/{id}")).StatusCode);
        }
        Assert.False(Directory.Exists(_storageRoot) && Directory.EnumerateFiles(_storageRoot, "*", SearchOption.AllDirectories).Any());
    }

    [Fact]
    public async Task Upload_read_download_and_delete_with_the_access_rule()
    {
        await using var factory = Factory();
        var owner = await SignedInClient(factory);
        var other = await SignedInClient(factory);
        var bytes = Bytes.Of(2048);

        // upload: the client claims text/html; the server stores the type of the extension
        var upload = await owner.PostAsync("/api/attachments", FileForm(bytes, "Report Final.PDF", "text/html"));
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var created = await Json(upload);
        var id = created.GetProperty("id").GetGuid();
        Assert.Equal("application/pdf", created.GetProperty("contentType").GetString());
        Assert.Equal(2048, created.GetProperty("sizeBytes").GetInt64());
        Assert.False(created.TryGetProperty("storagePath", out _));
        var stored = Assert.Single(Directory.EnumerateFiles(_storageRoot, $"{id:N}.pdf", SearchOption.AllDirectories));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(stored));     // stored under the configured root, by its relative key

        // another signed-in user CAN read the details and download
        foreach (var client in new[] { owner, other })
        {
            var details = await client.GetAsync($"/api/attachments/{id}");
            Assert.Equal(HttpStatusCode.OK, details.StatusCode);
            Assert.Equal("Report Final.PDF", (await Json(details)).GetProperty("originalFileName").GetString());

            var download = await client.GetAsync($"/api/attachments/{id}/content");
            Assert.Equal(HttpStatusCode.OK, download.StatusCode);
            Assert.Equal(bytes, await download.Content.ReadAsByteArrayAsync());
            Assert.Equal("application/pdf", download.Content.Headers.ContentType!.MediaType);
            Assert.Equal("attachment", download.Content.Headers.ContentDisposition!.DispositionType);
            Assert.Equal("Report Final.PDF", download.Content.Headers.ContentDisposition.FileNameStar);
            Assert.Equal("nosniff", Assert.Single(download.Headers.GetValues("X-Content-Type-Options")));
        }

        // another signed-in user CANNOT delete: the same 404 as a missing id, and the file stays readable
        var refused = await other.DeleteAsync($"/api/attachments/{id}");
        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        Assert.Equal("attachment.not_found", await Code(refused));
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/attachments/{id}")).StatusCode);

        // the uploader deletes; afterwards it is not found for everyone
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/attachments/{id}")).StatusCode);
        foreach (var client in new[] { owner, other })
        {
            var gone = await client.GetAsync($"/api/attachments/{id}");
            Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
            Assert.Equal("attachment.not_found", await Code(gone));
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/attachments/{id}/content")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/attachments/{id}")).StatusCode);
        }
    }

    [Fact]
    public async Task Business_failures_are_problem_details_with_a_stable_code()
    {
        await using var factory = Factory();
        var client = await SignedInClient(factory);

        var tooLarge = await client.PostAsync("/api/attachments", FileForm(Bytes.Of(3_145_729)));      // above 3 MB, below 3.5 MiB
        Assert.Equal(HttpStatusCode.BadRequest, tooLarge.StatusCode);
        Assert.Equal("attachment.too_large", await Code(tooLarge));

        var wrongType = await client.PostAsync("/api/attachments", FileForm(Bytes.Of(10), "script.exe", "application/pdf"));
        Assert.Equal(HttpStatusCode.BadRequest, wrongType.StatusCode);
        Assert.Equal("attachment.type_not_allowed", await Code(wrongType));

        var empty = await client.PostAsync("/api/attachments", FileForm([], "empty.pdf"));
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        var missing = await client.GetAsync($"/api/attachments/{Guid.NewGuid()}/content");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("attachment.not_found", await Code(missing));
        Assert.Null(missing.Content.Headers.ContentDisposition);       // failures are problem details, never a file
    }

    [Fact]
    public async Task A_request_above_the_3_5_MiB_limit_is_rejected_with_413()
    {
        await using var factory = Factory();
        var client = await SignedInClient(factory);
        var response = await client.PostAsync("/api/attachments", FileForm(Bytes.Of((int)AttachmentsController.MaxRequestBytes + 1024)));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("request.too_large", await Code(response));
        Assert.False(Directory.Exists(_storageRoot) && Directory.EnumerateFiles(_storageRoot, "*", SearchOption.AllDirectories).Any());
    }

    [Fact]
    public async Task Without_a_configured_storage_upload_and_download_answer_503()
    {
        await using var factory = Factory(s => s.AddSingleton<IFileStorage, UnconfiguredFileStorage>());
        var client = await SignedInClient(factory);
        var response = await client.PostAsync("/api/attachments", FileForm(Bytes.Of(10)));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("integration.not_configured", await Code(response));
    }

    [Fact]
    public async Task Invalid_attachment_options_stop_the_host_at_start_up()
    {
        await using var factory = Factory(s => s.Configure<AttachmentOptions>(o => o.MaxSizeBytes = AttachmentsController.MaxRequestBytes));
        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        var validation = Unwrap(error).OfType<OptionsValidationException>().FirstOrDefault();
        Assert.NotNull(validation);
        Assert.Contains(validation.Failures, f => f.Contains("MaxSizeBytes"));
    }

    private static IEnumerable<Exception> Unwrap(Exception? e)
    {
        for (; e is not null; e = e.InnerException)
        {
            yield return e;
            if (e is AggregateException aggregate)
                foreach (var inner in aggregate.InnerExceptions.SelectMany(Unwrap)) yield return inner;
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_storageRoot)) Directory.Delete(_storageRoot, recursive: true);
    }
}
