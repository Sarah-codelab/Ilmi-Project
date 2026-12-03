using System.Security.Cryptography;
using Ilmi.Modules.Cms.Infrastructure;
using Ilmi.Modules.Family.Infrastructure;
using Ilmi.Modules.Notifications.Infrastructure;
using Ilmi.Modules.Platform.Application;
using Ilmi.Modules.Platform.Infrastructure;
using Ilmi.Modules.Platform.Presentation;
using Ilmi.Modules.Support.Infrastructure;
using Ilmi.Modules.UsersIdentity.Application;
using Ilmi.Modules.UsersIdentity.Infrastructure;
using Ilmi.Modules.UsersIdentity.Infrastructure.ExternalServices;
using Ilmi.Modules.UsersIdentity.Presentation;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// ---- Users & Identity ---------------------------------------------------------------------------------------------
// Secrets and the connection string come from user-secrets or environment variables, never from committed files:
//   ConnectionStrings:UsersIdentity, UsersIdentity:Crypto:OtpHmacKey, UsersIdentity:Crypto:PayloadEncryptionKey (Base64, 32 bytes)
var connectionString = config.GetConnectionString("UsersIdentity")
    ?? throw new InvalidOperationException("ConnectionStrings:UsersIdentity is not configured. Use user-secrets or an environment variable.");
var crypto = config.GetSection("UsersIdentity:Crypto").Get<IdentityCryptoOptions>() ?? new IdentityCryptoOptions();
if (builder.Environment.IsDevelopment())
{
    // Development convenience only: missing keys become random per-process keys (pending OTPs do not survive a restart).
    crypto.OtpHmacKey ??= Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    crypto.PayloadEncryptionKey ??= Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
}
var security = config.GetSection("UsersIdentity:Security").Get<IdentitySecurityOptions>() ?? new IdentitySecurityOptions();
// Email delivery (Brevo transactional API). Non-secret settings are in appsettings.json. Secrets, in user-secrets or environment variables:
//   UsersIdentity:Email:Brevo:ApiKey and :FromAddress (a sender verified in Brevo). Empty ApiKey = not configured (HTTP 503).
var brevo = config.GetSection("UsersIdentity:Email:Brevo").Get<BrevoEmailOptions>();

builder.Services.AddUsersIdentityApplication(security);
builder.Services.AddUsersIdentityInfrastructure(connectionString, crypto, security, brevo);
builder.Services.AddUsersIdentityPresentation();

// ---- Other modules' persistence. One database, one schema per module. Each module may use its own connection string
// (ConnectionStrings:Platform, :Notifications, :Family, :Cms, :Support); without one, the Users & Identity connection is used.
// Platform attachments: local file storage in Development only (Attachments:LocalStorage:RootPath, absolute, outside the web and
// content roots; default: a folder under the OS temp folder). Every other environment answers 503 until a production adapter exists (F001).
var localStorage = builder.Environment.IsDevelopment()
    ? new LocalFileStorageOptions(
        config["Attachments:LocalStorage:RootPath"] ?? Path.Combine(Path.GetTempPath(), "Ilmi", "attachments"),
        builder.Environment.WebRootPath, builder.Environment.ContentRootPath)
    : null;
builder.Services.AddPlatformApplication();
builder.Services.AddPlatformInfrastructure(config.GetConnectionString("Platform") ?? connectionString, localStorage);
builder.Services.AddPlatformPresentation();
builder.Services.AddNotificationsInfrastructure(config.GetConnectionString("Notifications") ?? connectionString);
builder.Services.AddFamilyInfrastructure(config.GetConnectionString("Family") ?? connectionString);
builder.Services.AddCmsInfrastructure(config.GetConnectionString("Cms") ?? connectionString);
builder.Services.AddSupportInfrastructure(config.GetConnectionString("Support") ?? connectionString);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.AddSecurityDefinition("session", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", Description = "Session token returned by the login endpoints."
    });
});

var app = builder.Build();

app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program;
