# Users & Identity module

Merged from the former *Users* and *Identity* modules. Owns every person-related fact and the single, centralised
authentication infrastructure for **both user types** (`External` and `Internal`). Schema `users`, one `UsersIdentityDbContext`.

**Status: implemented.** SRS scope: UC002-UC008 (registration, login, OTP, passwords, Google/Apple, Quick Login, profile).
Design: [database-design.md](../../../docs/database/database-design.md) · ERD: [erd.md](../../../docs/database/erd.md).

Three concepts that are never merged: **UserType** (External/Internal, `users.user_type`), **LifeStage** (Child/Teen/Adult, External only, age based, `external_user_profiles.life_stage`)
and **Rule** (Child/Teen/Adult/Parent/RegistrationOfficer, business category, one current Rule per user). Registration Officer is a Rule only: its permissions are undefined.
Internal security roles and permissions are separate and not designed yet.

## Tables (21, schema `users`), built on ASP.NET Core Identity

**`users` is ASP.NET Core Identity's users table (`AspNetUsers`, renamed to snake_case) and the main users table.** Two profile tables carry the profile attributes, each keyed by a foreign key to it.
Every column, index and constraint is documented in [db-table-reference.md](../../../docs/database/db-table-reference.md) and [database-design.md](../../../docs/database/database-design.md) section 3.1.

| Area | Tables |
|---|---|
| Main users table | `users`: Identity's email, password hash, lockout and security stamp, plus `password_changed_at`, `first_name`, `last_name`, `user_type`, `account_status`, `activation_expires_at`, `is_active`, audit columns. No mobile number, no age group |
| Profiles (PK/FK `user_id` to `users`; the application checks the user type) | `external_user_profiles` (date of birth, gender, life stage, mobile country id + national number + E.164, QR code, avatar, terms) · `internal_users` (mobile phone E.164, avatar, date of birth, `updated_at`, `updated_by_user_id`; no employee attributes: none are defined) |
| Identity's standard tables (snake_case, RESTRICT) | `roles`, `user_roles`, `user_claims`, `role_claims`, `user_logins` (Google / Apple, plus `provider_email`, `is_private_relay`, `created_at`, `last_used_at`), `user_tokens` |
| Reference data | `avatars`, `disability_types` (seeded: SRS DDL02), `rules` (seeded: 5 Rules, with `user_type`, `age_from`, `age_to`) |
| Declared needs and preferences | `user_accessibility_needs` (composite PK junction on the External profile), `user_settings` (language, `marketing_emails_opt_in`, `newsletter_opt_in`) |
| Rules | `user_rule_assignments` (PK `user_id`: one current Rule), `user_rule_history` (append-only) |
| Module authentication | `otp_challenges`, `verification_lockouts` (scopes `OtpEmail`, `AddDependent`), `user_sessions` (sliding, default one year), `quick_login_registrations`, `login_audit` (append-only) |

**Mobile numbers are unique across all External accounts, children included** (`ux_external_user_profiles_mobile_e164` over the full international number); internal phones are not unique. Email is the login identifier. Passwords (Identity hash), lockout (5 failures, 10 minutes) and external logins are handled by Identity;
social-only users have a null `password_hash`. Identity roles are security roles, separate from the business Rules.

## Identity is isolated from the Domain

The Domain `User` is a plain class. `ApplicationUser : IdentityUser<Guid>`, `ApplicationRole`, `UserManager` and the Identity DbContext are in **Infrastructure**; both user classes map the same `users` row (EF Core table splitting).
Use cases depend only on the `IUserAccountManager` port, implemented in Infrastructure by `UserAccountManager`. Architecture tests enforce this.

## Layers

| Project | Contents |
|---|---|
| `Contracts` | `IUserDirectory`, `IUserRuleService` (Family: Adult ↔ Parent), `IAddDependentLockout`, DTOs. The only surface other modules may use |
| `Domain` | `User` (plain class, no Identity) with `ExternalUser` (external_user_profiles) / `InternalUser` profiles, settings, needs, Rule assignments/history, OTP, sessions, Quick Login, audit; `AgeBands`, `EmailAddress`, `QrCode`; enums |
| `Application` | commands/queries/handlers (`Commands|Queries/Users|Identity`), FluentValidation validators, `OtpService`, `SessionService`, ports for the Identity account manager, email, social tokens and Quick Login crypto |
| `Infrastructure` | `UsersIdentityDbContext` (an `IdentityDbContext`), `ApplicationUser` / `ApplicationRole` (Identity), entity configurations, `UserAccountManager` (implements `IUserAccountManager` over `UserManager`), `AuditSaveChangesInterceptor` (UpdatedOn, append-only guard), repositories, security adapters, migrations `InitialUsersIdentity` and `AlignWithDbReferenceRev3` |
| `Presentation` | `AuthController`, `QuickLoginController`, `MeController`, `LookupsController`, session authentication handler, problem-details mapping |

## HTTP API (see Swagger in Development)

| Area | Endpoints |
|---|---|
| Registration | `POST /api/auth/register/request` → `register/verify` (email OTP, generated password emailed) · `register/external` (Google/Apple, no password) |
| Login | `POST /api/auth/login` (email + password) → `login/verify-otp` (session) · `login/external` · `otp/resend` |
| Passwords | `POST /api/auth/password/forgot`, `password/reset`, `password/change` (disables Quick Login) |
| Session | `POST /api/auth/logout` (revokes the session; a session otherwise slides and expires after a year without use) |
| Quick Login | `POST /api/auth/quick-login/register`, `disable`, `challenge`, `login` (device key + signed challenge; the Device PIN never reaches the backend) |
| Me | `GET/PUT /api/me`, `/api/me/settings`, `/api/me/accessibility-needs`, `GET /api/me/rules` |
| Lookup | `GET /api/lookups/disability-types` (public) |

Account deactivation/activation and the administrative access gate exist as Application commands but are not exposed over HTTP until the internal authorization model is defined.

## One-time codes (OTP)

All email one-time codes go through one service, `OtpService` (`Application/Common`). Registration, login, password reset, dependent creation and email change call it; no handler generates, hashes or verifies a code itself. Delivery is separate: the service only calls the `IIdentityEmailSender` port.

| Piece | Layer | Responsibility |
|---|---|---|
| `OtpChallenge`, `VerificationLockout`, `OtpPurpose` | Domain | one row per code (`users.otp_challenges`), the per-email failure lock, the purposes `Registration`, `Login`, `PasswordReset`, `DependentCreation`, `EmailChange` |
| `OtpService` | Application | `IssueAsync`, `VerifyAsync`, `ResendAsync`: cooldown, request limit, supersede, attempt limit, single use |
| `IOtpRepository` | Application port | lookups plus the atomic `TryConsumeAsync`, `SupersedeActiveAsync`, `CountRecentSendsAsync` |
| `IOtpCodeService` | Application port | `GenerateCode`, `Hash` (HMAC) |
| `OtpCodeService` | Infrastructure | `RandomNumberGenerator` codes; HMAC-SHA-256 keyed with `UsersIdentity:Crypto:OtpHmacKey`, bound to purpose + normalised email + code |
| `IIdentityEmailSender` | Application port | `SendOtpAsync(email, purpose, code, lifetime)` |

```text
(every step below runs inside the per-email lock)
Issue   lockout? -> cooldown? -> request limit? -> supersede older open codes -> generate -> store HMAC -> save -> email
Resend  lockout? -> row exists and open? -> resend limit? -> cooldown? -> request limit? -> new code on the SAME row -> save -> email
Verify  lockout? -> latest row usable (open, not expired)? -> constant-time HMAC compare
          wrong : attempt + lockout counter (a locked-out row is consumed)
          right : atomic UPDATE ... WHERE consumed_at IS NULL AND expires_at > now  (1 row = success, 0 rows = lost the race)
```

Rules:

- **Concurrency.** Every issue, resend and verify for one email runs in one transaction that first takes a per-email lock (`sp_getapplock`, owner = transaction, resource = the same hashed scope key as the lockout row; `IOtpRepository.LockVerificationScopeAsync`) and then reads its state fresh. Parallel requests for one email therefore run one after another, so a failed attempt is counted exactly once, `OtpMaxAttempts` cannot be overshot, the cooldown and the request limit cannot be bypassed, and a right code cannot win after a parallel request has set the lock. Requests for different emails do not wait for each other. The lock needs no extra table or column and is released at commit or rollback; waiting is limited to 15 seconds. The email is sent after the commit.
- **Single use.** Consumption is also one conditional `UPDATE ... WHERE consumed_at IS NULL AND expires_at > now`, the final guard: exactly one request gets the result, the other receives `otp.invalid_or_expired`.
- **Cooldown.** A new code for the same email and purpose (a fresh issue or a resend) is refused with `otp.resend_cooldown` until `OtpResendCooldownSeconds` have passed since the last send. A consumed challenge does not block a new one.
- **Request limit.** At most `OtpMaxRequests` codes per email address (all purposes together) within `OtpRequestWindowMinutes`, otherwise `otp.request_limit_reached`. A challenge counts its creation plus its resends, so the count is a conservative upper bound.
- **Supersede policy.** Issuing a new code consumes every earlier open challenge of the same email and purpose. A resend instead re-issues the code on the same row (`resend_count` + 1), so failed attempts are never reset by asking for a new code.
- **Attempts.** `OtpMaxAttempts` failures per email (shared by all purposes) lock verification and new codes for `OtpLockMinutes` (`otp.locked`).
- **Password reset never discloses** the cooldown or the request limit: only a lock is reported, an unknown address gets the same success.
- Codes are never logged or returned; only the keyed hash is stored. Failure answers are the same for unknown, expired, used and wrong codes.

Settings (`UsersIdentity:Security`, defaults shown). They are validated when the host starts: an out-of-range value, or a missing or malformed crypto key, stops the application with a message that names the setting.

| Key | Default | Allowed |
|---|---|---|
| `OtpLength` | 4 | 4 to 9 |
| `OtpExpirySeconds` | 180 | 30 to 3600 |
| `OtpMaxAttempts` | 5 | 1 to 100 |
| `OtpLockMinutes` | 10 | 1 to 1440 |
| `OtpMaxResends` | 3 | 0 to 100 |
| `OtpResendCooldownSeconds` | 60 | 0 (off) to `OtpExpirySeconds` |
| `OtpMaxRequests` | 5 | 1 to 1000 |
| `OtpRequestWindowMinutes` | 10 | 1 to 1440 |

The HMAC key is a secret and is never in `appsettings.json`: `UsersIdentity:Crypto:OtpHmacKey` (Base64, at least 32 bytes) comes from user-secrets or an environment variable.

**Using it from a new use case.** Inject `OtpService`, call `IssueAsync(purpose, email, userId, initiatedBy, encryptedPayload, ct)` and return its `Result`, then `VerifyAsync(purpose, email, code, ct)`, which yields the user id and the (still encrypted) payload. Add a value to `OtpPurpose` only for a genuinely new purpose (it is part of the HMAC input and of the `ck_otp_challenges_purpose` check, so it needs a migration). Do not add controllers for the OTP service itself; reuse `POST /api/auth/otp/resend`.

**Email delivery (Brevo).** `IIdentityEmailSender` is implemented by `BrevoIdentityEmailSender` (`Infrastructure/ExternalServices/BrevoEmailSender.cs`), which posts to the Brevo transactional API (`POST https://api.brevo.com/v3/smtp/email`, `api-key` header, plain `HttpClient`, no extra package). It is registered only when `UsersIdentity:Email:Brevo:ApiKey` is set; otherwise the module keeps `UnconfiguredEmailSender` (HTTP 503). Every email is addressed to exactly the address the calling flow passes in (registration: the address in the request; login and password reset: the account's email; resend: the address stored on the challenge). Nothing in the sender chooses, rewrites or overrides a recipient, and there is no test-recipient setting. Subjects and bodies are in `IdentityEmailContent`, apart from the OTP rules. A rejected or failed send is raised as `ExternalIntegrationException` (HTTP 503, Brevo's status and error text kept on `InnerException` and written to the log as a warning) so a code that was never sent is not reported as sent. The code, the password, the recipient and the API key never appear in a log, an exception message or an error response. Settings are validated at startup (the host stops with a message naming the setting; the key is never printed).

| Key | Default | Secret |
|---|---|---|
| `UsersIdentity:Email:Brevo:ApiKey` | empty (= not configured) | **yes** |
| `UsersIdentity:Email:Brevo:FromAddress` | required when the key is set; must be a sender verified in Brevo | no (set it in user-secrets or the environment, it is account specific) |
| `UsersIdentity:Email:Brevo:FromName` | `Ilmi` | no |
| `UsersIdentity:Email:Brevo:BaseUrl` | `https://api.brevo.com/v3` (https only) | no |
| `UsersIdentity:Email:Brevo:TimeoutSeconds` | 30 | no |

Brevo account setup:

1. Create an account at https://www.brevo.com (the free plan allows about 300 emails a day). New accounts may have to complete Brevo's account validation before transactional email is allowed.
2. **Verify a sender.** In Brevo go to Senders, Domains and Dedicated IPs. Either add a single sender (an address you can receive mail at; Brevo sends it a confirmation link) or authenticate your own domain (add the DKIM, DMARC and Brevo-code DNS records). `FromAddress` must be exactly that verified sender, otherwise Brevo answers HTTP 400 "sender is not valid". Gmail, Yahoo and similar free addresses as a sender are accepted by Brevo but are often filtered as spam; a domain you own is recommended for real use.
3. **Create an API key.** SMTP & API, then API Keys, then Generate a new API key (it starts with `xkeysib-`; shown once).
4. If Brevo answers HTTP 401 with "unrecognised IP address", add your IP under Security, Authorised IPs, or deactivate blocking.

```powershell
# development (user-secrets are already initialised for src/Host/Ilmi.Api); restart the API afterwards
dotnet user-secrets set "UsersIdentity:Email:Brevo:ApiKey" "<xkeysib-...>" --project src/Host/Ilmi.Api
dotnet user-secrets set "UsersIdentity:Email:Brevo:FromAddress" "<the verified sender>" --project src/Host/Ilmi.Api

# production: environment variables (double underscore = ":")
UsersIdentity__Email__Brevo__ApiKey=<xkeysib-...>
UsersIdentity__Email__Brevo__FromAddress=<the verified sender>
```

The wording of the emails is a minimal English placeholder: the approved texts (and Arabic) still have to be supplied, then changed only in `IdentityEmailContent`. The Notifications module is expected to take over delivery (outbox) later by registering its own `IIdentityEmailSender`. No SMS delivery exists: a future mobile verification would add a second sender port and a channel on the challenge, which is a separate decision.

## Configuration

| Key | Purpose |
|---|---|
| `ConnectionStrings:UsersIdentity` | SQL Server connection. Development uses LocalDB `(localdb)\MSSQLLocalDB`, database `Ilmi`, integrated Windows authentication (no credentials) from `src/Host/Ilmi.Api/appsettings.Development.json`. Other environments use user-secrets or an environment variable |
| `UsersIdentity:Crypto:OtpHmacKey` | Base64, ≥ 32 bytes: HMAC key for OTP codes (never committed) |
| `UsersIdentity:Crypto:PayloadEncryptionKey` | Base64, 32 bytes: AES-GCM key for pending registration payloads (never committed) |
| `UsersIdentity:Email:Brevo:*` | email delivery; see "One-time codes (OTP)" (the API key is a secret) |
| `UsersIdentity:Security:*` | non-secret limits (defaults are the SRS / confirmed values; see `appsettings.json`). The OTP keys are listed in "One-time codes (OTP)" |

In Development, missing crypto keys are replaced by random per-process keys. Migrations are never applied automatically. To apply them:

```powershell
$env:ILMI_USERSIDENTITY_CONNECTION = "Server=(localdb)\MSSQLLocalDB;Database=Ilmi;Integrated Security=true;TrustServerCertificate=true"
dotnet ef database update --project src/Modules/UsersIdentity/Ilmi.Modules.UsersIdentity.Infrastructure --startup-project src/Modules/UsersIdentity/Ilmi.Modules.UsersIdentity.Infrastructure --context UsersIdentityDbContext
```

## Integrations that still need configuration

| Port | Today | Needed |
|---|---|---|
| `IIdentityEmailSender` | Brevo (`BrevoIdentityEmailSender`) once `UsersIdentity:Email:Brevo:ApiKey` and `:FromAddress` are configured; until then it refuses to send (HTTP 503). Never logs codes or passwords | a Brevo account, a verified sender and an API key; approved email wording; later the Notifications module (delivery outbox) |
| `IExternalIdentityVerifier` | refuses every Google/Apple token (HTTP 503) | provider client ids and signing-key validation |
| Mobile length per country | checked against `Platform.Contracts.ICountryDirectory` (min/max length); the catalogue is seeded (245 countries and territories, migration `SeedCountryCallingCodes`), so registration can succeed against a real database | confirm which countries the SRS list DDL03 (63) allows, then deactivate the rest |
| Limits from `system_settings` | read from configuration | Platform module |

## Open decisions that affect this module

Single or several Rules per user (Q17) · Registration Officer permissions/assignment (Q18) · Pending Activation expiry consequences (Q19) ·
Parent Add Dependent failed-attempt threshold (Q21; the 10-minute lock is implemented) · Internal users' Rule and attributes (Q30, Q31) ·
who may deactivate accounts or close the access gate (Q32). Q15 and Q16 remain deferred.
