using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Application.Commands.Users;
using Ilmi.Modules.UsersIdentity.Domain.ValueObjects;
using Ilmi.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>Login, Registration and OTP over real HTTP against the real API host: status codes, bodies, logs and bypass attempts.</summary>
[Collection("sql")]
public class AuthSuiteApiTests(SqlServerFixture db, ITestOutputHelper output)
{
    private const string WrongPassword = "Definitely-wrong-1";

    private static Dictionary<string, object?> FormBody(string? email = null, string? mobile = null) => new()
    {
        ["firstName"] = "Sara", ["lastName"] = "Alharbi", ["email"] = email ?? TestApp.NewEmail(), ["mobileCountryId"] = 1,
        ["mobileNationalNumber"] = mobile ?? TestApp.NewMobile(), ["dateOfBirth"] = "1990-05-20", ["gender"] = "Female",
        ["newsletterOptIn"] = true, ["disabilityTypeIds"] = new[] { 1, 3 }, ["language"] = "en", ["acceptedTerms"] = true
    };

    private static async Task<(HttpStatusCode Status, string Body, JsonElement? Json)> Post(HttpClient client, string path, object? body)
    {
        var response = await client.PostAsJsonAsync(path, body);
        var text = await response.Content.ReadAsStringAsync();
        JsonElement? json = null;
        try { json = JsonDocument.Parse(text).RootElement.Clone(); } catch (JsonException) { }
        return (response.StatusCode, text, json);
    }

    private static string? Code(JsonElement? json) => json is { ValueKind: JsonValueKind.Object } j && j.TryGetProperty("code", out var c) ? c.GetString() : null;

    /// <summary>Registers through HTTP and returns (email, generated password, user id).</summary>
    private static async Task<(string Email, string Password, Guid UserId)> Register(HttpClient client, RecordingEmailSender mail, string? email = null)
    {
        var body = FormBody(email);
        var requested = await Post(client, "/api/auth/register/request", body);
        Assert.Equal(HttpStatusCode.OK, requested.Status);
        var verified = await Post(client, "/api/auth/register/verify", new { email = body["email"], code = mail.LastOtp });
        Assert.Equal(HttpStatusCode.Created, verified.Status);
        return ((string)body["email"]!, mail.LastPassword!, verified.Json!.Value.GetProperty("userId").GetGuid());
    }

    // ------------------------------------------------------------------------------------------------ login over HTTP
    [Fact(DisplayName = "API-001 Malformed login requests are refused with 400 or 415 and never reach the handler")]
    public async Task API_001()
    {
        var mail = new RecordingEmailSender();
        await using var factory = ApiHost.Create(db, mail);
        var client = factory.CreateClient();
        var results = new List<string>();

        async Task<HttpStatusCode> Raw(string label, HttpContent content)
        {
            var r = await client.PostAsync("/api/auth/login", content);
            results.Add($"{label}: {(int)r.StatusCode}");
            return r.StatusCode;
        }
        Assert.Equal(HttpStatusCode.BadRequest, await Raw("empty object", new StringContent("{}", Encoding.UTF8, "application/json")));
        Assert.Equal(HttpStatusCode.BadRequest, await Raw("broken json", new StringContent("{bad", Encoding.UTF8, "application/json")));
        Assert.Equal(HttpStatusCode.BadRequest, await Raw("no body", new StringContent("", Encoding.UTF8, "application/json")));
        Assert.Equal(HttpStatusCode.BadRequest, await Raw("null fields", new StringContent("{\"email\":null,\"password\":null}", Encoding.UTF8, "application/json")));
        Assert.Equal(HttpStatusCode.BadRequest, await Raw("wrong types", new StringContent("{\"email\":123,\"password\":true}", Encoding.UTF8, "application/json")));
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, await Raw("plain text", new StringContent("email=a@b.com", Encoding.UTF8, "text/plain")));

        Obs.Write(output, string.Join("; ", results) + $"; emails sent={mail.OtpCount}");
        Assert.Equal(0, mail.OtpCount);
    }

    [Fact(DisplayName = "API-002 Login returns 400 for invalid input, 401 for bad credentials (identical for unknown email and wrong password), 423 when locked, 403 when inactive")]
    public async Task API_002()
    {
        var mail = new RecordingEmailSender();
        await using var factory = ApiHost.Create(db, mail);
        var client = factory.CreateClient();
        var (email, password, userId) = await Register(client, mail);
        var (email2, password2, userId2) = await Register(client, mail);
        var seen = new List<string>();

        var invalidEmail = await Post(client, "/api/auth/login", new { email = "nope", password });
        var emptyPassword = await Post(client, "/api/auth/login", new { email, password = "" });
        var unknown = await Post(client, "/api/auth/login", new { email = TestApp.NewEmail(), password = WrongPassword });
        var wrong = await Post(client, "/api/auth/login", new { email, password = WrongPassword });
        seen.Add($"invalid email {(int)invalidEmail.Status} {Code(invalidEmail.Json)}; empty password {(int)emptyPassword.Status} {Code(emptyPassword.Json)}; unknown email {(int)unknown.Status} {Code(unknown.Json)}; wrong password {(int)wrong.Status} {Code(wrong.Json)}");
        Assert.Equal(HttpStatusCode.BadRequest, invalidEmail.Status);
        Assert.Equal("validation.failed", Code(invalidEmail.Json));
        Assert.Equal(HttpStatusCode.BadRequest, emptyPassword.Status);
        Assert.Equal("validation.failed", Code(emptyPassword.Json));
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.Status);
        Assert.Equal(Code(unknown.Json), Code(wrong.Json));
        Assert.Equal(unknown.Json!.Value.GetProperty("detail").GetString(), wrong.Json!.Value.GetProperty("detail").GetString());     // no enumeration through the message

        for (var i = 0; i < 4; i++) await Post(client, "/api/auth/login", new { email, password = WrongPassword });                    // 5 failures in total
        var locked = await Post(client, "/api/auth/login", new { email, password });
        seen.Add($"locked (correct password) {(int)locked.Status} {Code(locked.Json)}");
        Assert.Equal((HttpStatusCode)423, locked.Status);
        Assert.Equal("auth.account_locked", Code(locked.Json));

        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<ICommandHandler<DeactivateAccountCommand, Unit>>().HandleAsync(new DeactivateAccountCommand(userId2), default);
        var inactive = await Post(client, "/api/auth/login", new { email = email2, password = password2 });
        seen.Add($"inactive {(int)inactive.Status} {Code(inactive.Json)}");
        Assert.Equal(HttpStatusCode.Forbidden, inactive.Status);
        Assert.Equal("auth.account_inactive", Code(inactive.Json));
        Obs.Write(output, string.Join("; ", seen));
        _ = userId;
    }

    [Fact(DisplayName = "API-003 Login verification returns 200 with a session, 400 for wrong, expired, unknown or malformed codes and 423 after five failures")]
    public async Task API_003()
    {
        var mail = new RecordingEmailSender();
        var clock = new FakeClock();
        await using var factory = ApiHost.Create(db, mail, clock);
        var client = factory.CreateClient();
        var (email, password, _) = await Register(client, mail);
        var seen = new List<string>();

        await Post(client, "/api/auth/login", new { email, password });
        var good = mail.LastOtp!;
        var wrong = ((int.Parse(good) + 1) % 10000).ToString("D4");
        var emptyBody = await Post(client, "/api/auth/login/verify-otp", new { });
        var badClient = await Post(client, "/api/auth/login/verify-otp", new { email, code = good, clientType = "Tablet" });
        var emptyCode = await Post(client, "/api/auth/login/verify-otp", new { email, code = "", clientType = "Web" });
        var unknown = await Post(client, "/api/auth/login/verify-otp", new { email = TestApp.NewEmail(), code = "1234", clientType = "Web" });
        var wrongCode = await Post(client, "/api/auth/login/verify-otp", new { email, code = wrong, clientType = "Web" });
        seen.Add($"empty body {(int)emptyBody.Status}; unknown client type {(int)badClient.Status}; empty code {(int)emptyCode.Status} {Code(emptyCode.Json)}; unknown email {(int)unknown.Status} {Code(unknown.Json)}; wrong code {(int)wrongCode.Status} {Code(wrongCode.Json)}");
        Assert.Equal(HttpStatusCode.BadRequest, emptyBody.Status);
        Assert.Equal(HttpStatusCode.BadRequest, badClient.Status);
        Assert.Equal("validation.failed", Code(emptyCode.Json));
        Assert.Equal(HttpStatusCode.BadRequest, unknown.Status);
        Assert.Equal(Code(wrongCode.Json), Code(unknown.Json));
        Assert.Equal("otp.invalid_or_expired", Code(wrongCode.Json));

        var success = await Post(client, "/api/auth/login/verify-otp", new { email, code = good, clientType = "Web" });
        var shape = string.Join(",", success.Json!.Value.EnumerateObject().Select(p => p.Name).OrderBy(n => n));
        seen.Add($"success {(int)success.Status} fields=[{shape}]");
        Assert.Equal(HttpStatusCode.OK, success.Status);
        Assert.Equal("expiresAt,issuedAt,sessionId,token,userId", shape);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(client, "/api/auth/login/verify-otp", new { email, code = good, clientType = "Web" })).Status);   // replay

        clock.Advance(TimeSpan.FromSeconds(61));
        await Post(client, "/api/auth/login", new { email, password });
        var statuses = new List<string>();
        for (var i = 0; i < 5; i++)
        {
            var r = await Post(client, "/api/auth/login/verify-otp", new { email, code = "0000" == mail.LastOtp ? "0001" : "0000", clientType = "Web" });
            statuses.Add($"{(int)r.Status}");
        }
        seen.Add("five wrong codes: " + string.Join(",", statuses));
        Assert.Equal("400,400,400,400,423", string.Join(",", statuses));
        Obs.Write(output, string.Join("; ", seen));
    }

    // ------------------------------------------------------------------------------------------------ registration over HTTP
    [Fact(DisplayName = "API-004 Registration request returns 400 for every invalid field and sends no code")]
    public async Task API_004()
    {
        var mail = new RecordingEmailSender();
        await using var factory = ApiHost.Create(db, mail);
        var client = factory.CreateClient();
        var seen = new List<string>();

        var cases = new (string Label, Action<Dictionary<string, object?>>? Mutate, string? RawBody, string? ExpectedCode)[]
        {
            ("empty object", null, "{}", null),
            ("missing email", b => b.Remove("email"), null, null),
            ("missing first name", b => b.Remove("firstName"), null, null),
            ("blank first name", b => b["firstName"] = "  ", null, "validation.failed"),
            ("first name with a digit", b => b["firstName"] = "Sara1", null, "validation.failed"),
            ("last name with a symbol", b => b["lastName"] = "Al-Harbi", null, "validation.failed"),
            ("invalid email", b => b["email"] = "not-an-email", null, "validation.failed"),
            ("missing mobile", b => b.Remove("mobileNationalNumber"), null, null),
            ("null mobile", b => b["mobileNationalNumber"] = null, null, null),
            ("mobile too short", b => b["mobileNationalNumber"] = "12", null, "validation.failed"),
            ("mobile with letters", b => b["mobileNationalNumber"] = "5123abcd9", null, "validation.failed"),
            ("mobile wrong length for the country", b => b["mobileNationalNumber"] = "12345678", null, "registration.mobile_length_invalid"),
            ("unknown country", b => b["mobileCountryId"] = 999, null, "registration.unknown_country"),
            ("not a date", b => b["dateOfBirth"] = "not-a-date", null, null),
            ("impossible date", b => b["dateOfBirth"] = "2024-13-45", null, null),
            ("future date of birth", b => b["dateOfBirth"] = "2999-01-01", null, "registration.under_minimum_age"),
            ("age 12", b => b["dateOfBirth"] = "2015-01-01", null, "registration.under_minimum_age"),
            ("unknown gender text", b => b["gender"] = "Alien", null, null),
            ("language fr", b => b["language"] = "fr", null, "validation.failed"),
            ("terms not accepted", b => b["acceptedTerms"] = false, null, "validation.failed"),
            ("unknown disability type", b => b["disabilityTypeIds"] = new[] { 1, 999 }, null, "registration.unknown_disability_type"),
        };
        foreach (var (label, mutate, raw, expectedCode) in cases)
        {
            HttpResponseMessage response;
            if (raw is not null) response = await client.PostAsync("/api/auth/register/request", new StringContent(raw, Encoding.UTF8, "application/json"));
            else
            {
                var body = FormBody();
                mutate!(body);
                response = await client.PostAsJsonAsync("/api/auth/register/request", body);
            }
            var text = await response.Content.ReadAsStringAsync();
            var code = Code(JsonDocument.Parse(text).RootElement);
            seen.Add($"{label}: {(int)response.StatusCode}{(code is null ? "" : " " + code)}");
            Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"{label}: expected 400, got {(int)response.StatusCode}: {text}");
            if (expectedCode is not null) Assert.True(expectedCode == code, $"{label}: expected {expectedCode}, got {code}");
        }
        Obs.Write(output, string.Join("; ", seen) + $"; emails sent={mail.OtpCount}");
        Assert.Equal(0, mail.OtpCount);
    }

    [Fact(DisplayName = "API-005 A valid registration returns 200 with only expiry and resends left; extra fields such as userType or password are ignored")]
    public async Task API_005()
    {
        var mail = new RecordingEmailSender();
        await using var factory = ApiHost.Create(db, mail);
        var client = factory.CreateClient();
        var body = FormBody();
        body["userType"] = "Internal";
        body["password"] = "Chosen-by-the-client-1";
        body["passwordConfirmation"] = "Chosen-by-the-client-1";
        body["isActive"] = false;

        var requested = await Post(client, "/api/auth/register/request", body);
        var shape = string.Join(",", requested.Json!.Value.EnumerateObject().Select(p => p.Name).OrderBy(n => n));
        var verified = await Post(client, "/api/auth/register/verify", new { email = body["email"], code = mail.LastOtp });
        var login = await Post(client, "/api/auth/login", new { email = body["email"], password = "Chosen-by-the-client-1" });
        var loginGenerated = await Post(client, "/api/auth/login", new { email = body["email"], password = mail.LastPassword });

        await using var ctx = db.NewContext();
        var user = await ctx.Accounts.AsNoTracking().SingleAsync(u => u.NormalizedEmail == EmailAddress.Normalize((string)body["email"]!));
        Obs.Write(output, $"request: {(int)requested.Status} fields=[{shape}]; verify: {(int)verified.Status}; stored user type={user.UserType}, active={user.IsActive}; login with the client-supplied password: {(int)login.Status}; login with the generated password: {(int)loginGenerated.Status}");
        Assert.Equal(HttpStatusCode.OK, requested.Status);
        Assert.Equal("expiresAt,resendsRemaining", shape);
        Assert.Equal(HttpStatusCode.Created, verified.Status);
        Assert.Equal(Ilmi.Modules.UsersIdentity.Domain.Enums.UserType.External, user.UserType);
        Assert.True(user.IsActive);
        Assert.Equal(HttpStatusCode.Unauthorized, login.Status);
        Assert.Equal(HttpStatusCode.OK, loginGenerated.Status);
    }

    [Fact(DisplayName = "API-006 Registering an existing email or mobile returns 409 and sends no code")]
    public async Task API_006()
    {
        var mail = new RecordingEmailSender();
        await using var factory = ApiHost.Create(db, mail);
        var client = factory.CreateClient();
        var first = FormBody();
        await Post(client, "/api/auth/register/request", first);
        await Post(client, "/api/auth/register/verify", new { email = first["email"], code = mail.LastOtp });
        var sent = mail.OtpCount;

        var sameEmail = await Post(client, "/api/auth/register/request", FormBody(email: ((string)first["email"]!).ToUpperInvariant()));
        var sameMobile = await Post(client, "/api/auth/register/request", FormBody(mobile: (string)first["mobileNationalNumber"]!));

        Obs.Write(output, $"same email {(int)sameEmail.Status} {Code(sameEmail.Json)}; same mobile {(int)sameMobile.Status} {Code(sameMobile.Json)}; extra emails sent={mail.OtpCount - sent}");
        Assert.Equal(HttpStatusCode.Conflict, sameEmail.Status);
        Assert.Equal("registration.email_taken", Code(sameEmail.Json));
        Assert.Equal(HttpStatusCode.Conflict, sameMobile.Status);
        Assert.Equal("registration.mobile_taken", Code(sameMobile.Json));
        Assert.Equal(sent, mail.OtpCount);
    }

    // ------------------------------------------------------------------------------------------------ secrets
    [Fact(DisplayName = "API-007 No API response ever contains an OTP code or the generated password; the session token appears only in the successful login response")]
    public async Task API_007()
    {
        var mail = new RecordingEmailSender();
        var clock = new FakeClock();
        await using var factory = ApiHost.Create(db, mail, clock, otpLength: 9);       // a 9-digit code cannot appear in a response by chance
        var client = factory.CreateClient();
        var bodies = new List<(string Label, string Body)>();
        async Task<JsonElement?> Step(string label, string path, object payload)
        {
            var r = await Post(client, path, payload);
            bodies.Add((label, r.Body));
            return r.Json;
        }

        var form = FormBody();
        var email = (string)form["email"]!;
        await Step("register/request", "/api/auth/register/request", form);
        var registrationCode = mail.LastOtp!;
        await Step("register/verify wrong code", "/api/auth/register/verify", new { email, code = "000000000" });
        await Step("register/verify", "/api/auth/register/verify", new { email, code = registrationCode });
        var password = mail.LastPassword!;
        await Step("login wrong password", "/api/auth/login", new { email, password = WrongPassword });
        await Step("login", "/api/auth/login", new { email, password });
        var loginCode = mail.LastOtp!;
        await Step("login/verify-otp wrong code", "/api/auth/login/verify-otp", new { email, code = "000000000", clientType = "Web" });
        var session = await Step("login/verify-otp", "/api/auth/login/verify-otp", new { email, code = loginCode, clientType = "Web" });
        var token = session!.Value.GetProperty("token").GetString()!;
        clock.Advance(TimeSpan.FromSeconds(61));
        await Step("otp/resend", "/api/auth/otp/resend", new { purpose = "Login", email });
        await Step("password/forgot", "/api/auth/password/forgot", new { email });

        var leaks = new List<string>();
        foreach (var (label, body) in bodies)
        {
            foreach (var (name, secret) in new[] { ("registration code", registrationCode), ("login code", loginCode), ("generated password", password) })
                if (body.Contains(secret)) leaks.Add($"{label} contains the {name}");
            if (label != "login/verify-otp" && body.Contains(token)) leaks.Add($"{label} contains the session token");
        }
        Obs.Write(output, $"{bodies.Count} responses checked for 2 codes, the generated password and the session token; leaks found: {(leaks.Count == 0 ? "none" : string.Join("; ", leaks))}; token present only in the login/verify-otp response={bodies.Count(b => b.Body.Contains(token)) == 1}");
        Assert.Empty(leaks);
        Assert.Contains(token, bodies.Single(b => b.Label == "login/verify-otp").Body);
    }

    [Fact(DisplayName = "API-008 Application logs (all levels) never contain an OTP code, the generated password, a session token or a full email-bearing payload")]
    public async Task API_008()
    {
        var mail = new RecordingEmailSender();
        var logs = new LogCapture();
        await using var factory = ApiHost.Create(db, mail, new FakeClock(), logs, otpLength: 9);
        var client = factory.CreateClient();
        var form = FormBody();
        var email = (string)form["email"]!;

        await Post(client, "/api/auth/register/request", form);
        var registrationCode = mail.LastOtp!;
        await Post(client, "/api/auth/register/verify", new { email, code = "000000001" });
        await Post(client, "/api/auth/register/verify", new { email, code = registrationCode });
        var password = mail.LastPassword!;
        await Post(client, "/api/auth/login", new { email, password = WrongPassword });
        await Post(client, "/api/auth/login", new { email, password });
        var loginCode = mail.LastOtp!;
        var session = await Post(client, "/api/auth/login/verify-otp", new { email, code = loginCode, clientType = "Web" });
        var token = session.Json!.Value.GetProperty("token").GetString()!;

        var lines = logs.Lines;
        var leaks = new List<string>();
        foreach (var (name, secret) in new[] { ("registration code", registrationCode), ("login code", loginCode), ("generated password", password), ("wrong password", WrongPassword), ("session token", token) })
            leaks.AddRange(lines.Where(l => l.Contains(secret)).Select(l => $"{name} in: {l[..Math.Min(l.Length, 80)]}"));
        Obs.Write(output, $"{lines.Count} log lines (all levels, including EF SQL commands) checked; leaks found: {(leaks.Count == 0 ? "none" : string.Join(" || ", leaks))}");
        Assert.True(lines.Count > 0, "no log lines were captured, the check would prove nothing");
        Assert.Empty(leaks);
    }

    // ------------------------------------------------------------------------------------------------ delivery failure and bypass
    [Fact(DisplayName = "API-009 When the code email cannot be sent the API answers 503 without the code or address, and no account is created")]
    public async Task API_009()
    {
        var mail = new RecordingEmailSender { OtpFailure = new ExternalIntegrationException("Email", "The email could not be sent. Try again later.") };
        await using var factory = ApiHost.Create(db, mail);
        var client = factory.CreateClient();
        var form = FormBody();
        var email = (string)form["email"]!;

        var r = await Post(client, "/api/auth/register/request", form);

        await using var ctx = db.NewContext();
        var accounts = await ctx.Accounts.CountAsync(u => u.NormalizedEmail == EmailAddress.Normalize(email));
        Obs.Write(output, $"status={(int)r.Status} code={Code(r.Json)} body={r.Body}; accounts={accounts}");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, r.Status);
        Assert.Equal("integration.not_configured", Code(r.Json));
        Assert.DoesNotContain(email, r.Body);
        Assert.Equal(0, accounts);
    }

    [Fact(DisplayName = "API-010 The OTP step cannot be skipped by calling the API directly")]
    public async Task API_010()
    {
        var mail = new RecordingEmailSender();
        await using var factory = ApiHost.Create(db, mail);
        var client = factory.CreateClient();
        var (email, password, _) = await Register(client, mail);
        var seen = new List<string>();

        var verifyWithoutRequest = await Post(client, "/api/auth/register/verify", new { email = TestApp.NewEmail(), code = "1234" });
        var loginVerifyWithoutPassword = await Post(client, "/api/auth/login/verify-otp", new { email, code = "1234", clientType = "Web" });
        var forged = new HttpClient(factory.Server.CreateHandler()) { BaseAddress = client.BaseAddress };
        forged.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "forged-token-value");
        var me = await forged.GetAsync("/api/me");
        var passwordOnlyDoesNotCreateASession = await Post(client, "/api/auth/login", new { email, password });
        var sessionFromPasswordStep = passwordOnlyDoesNotCreateASession.Json!.Value.TryGetProperty("token", out _);
        seen.Add($"register/verify without a request {(int)verifyWithoutRequest.Status} {Code(verifyWithoutRequest.Json)}; login/verify-otp without a password step {(int)loginVerifyWithoutPassword.Status} {Code(loginVerifyWithoutPassword.Json)}; forged bearer token on /api/me {(int)me.StatusCode}; password step returns a session token={sessionFromPasswordStep}");

        // Guessing: five wrong codes lock the email, then even the real code is refused.
        var real = mail.LastOtp!;
        var wrong = ((int.Parse(real) + 1) % 10000).ToString("D4");
        var codes = new List<string>();
        for (var i = 0; i < 5; i++) codes.Add(((int)(await Post(client, "/api/auth/login/verify-otp", new { email, code = wrong, clientType = "Web" })).Status).ToString());
        var afterLock = await Post(client, "/api/auth/login/verify-otp", new { email, code = real, clientType = "Web" });
        seen.Add($"five guesses: {string.Join(",", codes)}; real code afterwards: {(int)afterLock.Status} {Code(afterLock.Json)}");

        Assert.Equal(HttpStatusCode.BadRequest, verifyWithoutRequest.Status);
        Assert.Equal("otp.invalid_or_expired", Code(verifyWithoutRequest.Json));
        Assert.Equal(HttpStatusCode.BadRequest, loginVerifyWithoutPassword.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.False(sessionFromPasswordStep);
        Assert.Equal("400,400,400,400,423", string.Join(",", codes));
        Assert.Equal((HttpStatusCode)423, afterLock.Status);
        Obs.Write(output, string.Join("; ", seen));
    }

    [Fact(DisplayName = "API-011 Resend answers 200, or 400 during the cooldown and at the limit, 404 with nothing to resend and 400 for a purpose that cannot be resent")]
    public async Task API_011()
    {
        var mail = new RecordingEmailSender();
        var clock = new FakeClock();
        await using var factory = ApiHost.Create(db, mail, clock);
        var client = factory.CreateClient();
        var form = FormBody();
        var email = (string)form["email"]!;
        var seen = new List<string>();

        var nothing = await Post(client, "/api/auth/otp/resend", new { purpose = "Registration", email });
        await Post(client, "/api/auth/register/request", form);
        var cooling = await Post(client, "/api/auth/otp/resend", new { purpose = "Registration", email });
        var badPurpose = await Post(client, "/api/auth/otp/resend", new { purpose = "EmailChange", email });
        var unknownPurpose = await Post(client, "/api/auth/otp/resend", new { purpose = "Nonsense", email });
        seen.Add($"nothing to resend {(int)nothing.Status} {Code(nothing.Json)}; during cooldown {(int)cooling.Status} {Code(cooling.Json)}; EmailChange {(int)badPurpose.Status} {Code(badPurpose.Json)}; unknown purpose {(int)unknownPurpose.Status}");

        var okStatuses = new List<string>();
        for (var i = 0; i < 3; i++)
        {
            clock.Advance(TimeSpan.FromSeconds(61));
            var ok = await Post(client, "/api/auth/otp/resend", new { purpose = "Registration", email });
            okStatuses.Add($"{(int)ok.Status}/left {ok.Json!.Value.GetProperty("resendsRemaining").GetInt32()}");
        }
        clock.Advance(TimeSpan.FromSeconds(61));
        var limit = await Post(client, "/api/auth/otp/resend", new { purpose = "Registration", email });
        seen.Add($"three resends: {string.Join(", ", okStatuses)}; fourth {(int)limit.Status} {Code(limit.Json)}");
        Obs.Write(output, string.Join("; ", seen));

        Assert.Equal(HttpStatusCode.NotFound, nothing.Status);
        Assert.Equal("otp.nothing_to_resend", Code(nothing.Json));
        Assert.Equal(HttpStatusCode.BadRequest, cooling.Status);
        Assert.Equal("otp.resend_cooldown", Code(cooling.Json));
        Assert.Equal(HttpStatusCode.BadRequest, badPurpose.Status);
        Assert.Equal("validation.failed", Code(badPurpose.Json));
        Assert.Equal(HttpStatusCode.BadRequest, unknownPurpose.Status);
        Assert.Equal(["200/left 2", "200/left 1", "200/left 0"], okStatuses);
        Assert.Equal(HttpStatusCode.BadRequest, limit.Status);
        Assert.Equal("otp.resend_limit_reached", Code(limit.Json));
    }

    [Fact(DisplayName = "API-012 Password-reset request while email delivery fails: does the answer reveal whether the email is registered?")]
    public async Task API_012()
    {
        var mail = new RecordingEmailSender();
        await using var factory = ApiHost.Create(db, mail);
        var client = factory.CreateClient();
        var (healthyEmail, _, _) = await Register(client, mail);
        var (failingEmail, _, _) = await Register(client, mail);          // no reset request yet, so the cooldown cannot short-circuit the send

        var healthy = await Post(client, "/api/auth/password/forgot", new { email = healthyEmail });
        mail.OtpFailure = new ExternalIntegrationException("Email", "The email could not be sent. Try again later.");
        var unknown = await Post(client, "/api/auth/password/forgot", new { email = TestApp.NewEmail() });
        var known = await Post(client, "/api/auth/password/forgot", new { email = failingEmail });

        Obs.Write(output, $"delivery healthy, registered email: {(int)healthy.Status}; delivery failing: registered email {(int)known.Status} {Code(known.Json)}, unknown email {(int)unknown.Status}");
        Assert.Equal(HttpStatusCode.NoContent, healthy.Status);
        Assert.Equal(HttpStatusCode.NoContent, unknown.Status);
        Assert.Equal(unknown.Status, known.Status);                       // the same answer for registered and unknown emails: no enumeration
    }
}
