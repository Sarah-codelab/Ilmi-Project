# ilmi final database design (modular)

**Status:** design **approved** (all items in section 12 confirmed on 2026-11-26). **Revision 2 (2026-11-26):** Users & Identity now uses ASP.NET Core Identity in a **hybrid** form (decisions D1-D12 in [db-identity-reuse-analysis.md](db-identity-reuse-analysis.md), all confirmed). **Revision 2 amendment (2026-11-28):** `users.user_kind` → `user_type`; profile `user_type` → `life_stage`; profile `user_kind` removed; `notify_ilmi_special_needs` moved to `user_settings`; `rules` gains `user_type`, `age_from`, `age_to` (section 13). **Revision 3 (2026-12-01):** new general `platform.attachments` table; `support.ticket_attachments` becomes a link table (section 14). Not implemented yet. Build plan: [db-implementation-plan.md](db-implementation-plan.md). Column-by-column explanations: [db-table-reference.md](db-table-reference.md).
**Built from:** DD ([database-design.md](../database/database-design.md), rev 3) and P1 ([ilmi-phase1-analysis-and-db-plan.md](../database/ilmi-phase1-analysis-and-db-plan.md), rev 4).
The comparison and conflict list are in [db-comparison.md](db-comparison.md); diagrams in [db-diagrams.md](db-diagrams.md).

**Shape:** one SQL Server database, **6 modules = 6 schemas = 6 DbContexts = 6 migration histories**, **43 tables** (38 in revision 1, 42 in revision 2).

| # (build order) | Module | Schema | DbContext | Tables |
|---|---|---|---|---|
| 1 | Platform | `platform` | `PlatformDbContext` | 3 |
| 2 | Users & Identity | `users` | `UsersIdentityDbContext` (an `IdentityDbContext`) | 20 (7 from Identity + 13 custom) |
| 3 | Notifications | `notifications` | `NotificationsDbContext` | 4 |
| 4 | Family | `family` | `FamilyDbContext` | 1 |
| 5 | Cms | `cms` | `CmsDbContext` | 11 |
| 6 | Support | `support` | `SupportDbContext` | 4 |

---

## 1. Conventions (apply to every table)

| Topic | Rule | Origin |
|---|---|---|
| Naming | `snake_case` tables and columns. Plural table names. Every column that points to a user ends in `_user_id` (`created_by_user_id`, `guardian_user_id`). | DD + P1 (`_user_id`) |
| Enum values | `varchar(n)` + `CHECK (col IN (...))`, values in **PascalCase** identical to the C# enum member (EF `HasConversion<string>()`). A list that may grow without a deploy becomes a lookup table. | DD |
| Keys | Entities: `uniqueidentifier`, generated **by the application** with EF Core's sequential GUID generator (no `NEWSEQUENTIALID()` default, so the id is known before `SaveChanges`). High-volume logs: `bigint IDENTITY`. Lookups: `smallint` with a unique `code`. | DD |
| Time | `datetime2(3)`, UTC. `created_at` NOT NULL default `SYSUTCDATETIME()`. `updated_at` NOT NULL default `SYSUTCDATETIME()`, set by a per-module EF `SaveChangesInterceptor` (no triggers). Dates of birth are `date`. | DD + P1 |
| Audit set "A" | `created_at`, `updated_at`, `created_by_user_id` (null), `updated_by_user_id` (null) on mutable business tables. Append-only tables have `created_at` (or an event time) only. | DD |
| Concurrency | `row_version rowversion` where concurrent edits are plausible (users, profiles, settings, family links, tickets). | DD |
| Text | `nvarchar` for user text or Arabic; `varchar` for codes, hashes, tokens and ASCII. Field max 250, text area max 2500 (SRS). | P1 |
| Collation | Database default case-insensitive (`Latin1_General_100_CI_AS_SC_UTF8` or `..._CI_AS_SC`). `qr_code` uses `Latin1_General_100_BIN2`. | P1 |
| Secrets | Never stored in clear: password as an adaptive hash; OTP and refresh token as `binary(32)` HMAC/SHA-256; pending data as `varbinary(max)` ciphertext. | DD |
| Delete behaviour | `RESTRICT` (EF `DeleteBehavior.Restrict`) by default; `CASCADE` only for owned children (translations, attachment link rows such as `ticket_attachments`, accessibility needs); `SET NULL` only where stated. Users are never hard-deleted in Phase 1. | DD |
| JSON | `nvarchar(max)` + `CHECK (ISJSON(col) = 1)`. | both |
| Platform | SQL Server 2019+ / Azure SQL (filtered indexes, `ISJSON`, UTF-8 collations). TDE (AES-256) at rest; Dynamic Data Masking on email and mobile columns. | P1 |

## 2. Cross-module rules

1. **Physical FKs only inside one module (one schema).** No FK crosses a schema.
2. A cross-module reference is a plain column **by Id** (`uniqueidentifier` or `smallint`) with an index, marked **"logical →"** below. No navigation property, no join across DbContexts.
3. Existence is validated on write through the owning module's **Contracts** (for example `IUserDirectory.ExistsAsync(userId)`).
4. A write spanning two modules (for example "link a dependent" plus "guardian becomes Parent") runs in one transaction on the shared connection. An integrity job **reports** orphans and never deletes them.
5. Each module's migration history table lives in its own schema: `<schema>.__EFMigrationsHistory`.

### 2.1 All cross-module references (complete list)

| Column | In module | Points to | Null? |
|---|---|---|---|
| `external_user_profiles.mobile_country_id` | Users & Identity | Platform `country_calling_codes.id` | no |
| `user_rule_history.related_family_link_id` | Users & Identity | Family `family_links.id` | yes |
| `family_links.guardian_user_id`, `dependent_user_id`, `unlinked_by_user_id`, `created_by_user_id`, `updated_by_user_id` | Family | Users & Identity `users.id` | partly |
| `notifications.user_id`, `notification_deliveries.user_id`, `push_device_tokens.user_id` | Notifications | Users & Identity `users.id` | partly |
| `support_tickets.user_id` (null = guest), `support_tickets.mobile_country_id` | Support | Users & Identity `users.id`; Platform `country_calling_codes.id` | yes / no |
| `onboarding_completions.user_id` (null = guest) | Cms | Users & Identity `users.id` | yes |
| `system_settings.updated_by_user_id` | Platform | Users & Identity `users.id` | yes |
| `attachments.uploaded_by_user_id` (null = guest), `attachments.deleted_by_user_id` | Platform | Users & Identity `users.id` | yes |
| `ticket_attachments.attachment_id` | Support | Platform `attachments.id` | no |

Platform depends on nobody in the database (its user columns are audit back-references only). Users & Identity references only Platform (country) and Family (history only). Everything else points at `users.id`.

## 3. Users, roles and ASP.NET Core Identity

**Decision (revision 2): hybrid use of ASP.NET Core Identity.** Revision 1 used no Identity stores (only the password hasher). That decision is replaced; the full analysis and the confirmed decisions D1-D12 are in [db-identity-reuse-analysis.md](db-identity-reuse-analysis.md).

| Part | Implemented by |
|---|---|
| Account row, email, password hash, password lockout, security stamp | Identity user table `users.users` (`ApplicationUser : IdentityUser<Guid>`, with our business columns added) |
| Google / Apple login | Identity logins table `users.user_logins` (custom `IdentityUserLogin<Guid>` subclass with extra columns), **one per account** |
| Future security roles | Identity `users.roles`, `user_roles`, `role_claims` (empty in Phase 1) |
| Required by Identity, unused | `users.user_claims`, `users.user_tokens` |
| Profile, Rules, settings, OTP, OTP lockouts, sessions, Quick Login, login audit | **Custom tables** (Identity does not model them) |

Rules for the hybrid:

1. **Guid keys** (`IdentityUser<Guid>`, `IdentityRole<Guid>`), so every `user_id` in every module stays `uniqueidentifier` (D1).
2. All Identity tables live in schema `users` and are **renamed to snake_case** tables and columns through EF configuration (D3). The migration history is `users.__EFMigrationsHistory`.
3. Identity's foreign keys use **RESTRICT**, not Identity's default CASCADE (D8).
4. **Business Rules never go into `roles`.** `RoleManager` is only for future security roles.
5. Identity's lockout (`access_failed_count`, `lockout_end`) counts **wrong passwords only**; its limits are loaded at startup from `platform.system_settings` (`login.max_failures`, `login.lock_minutes`), so a change needs a restart (D7). OTP failures use `verification_lockouts`.
6. Identity's email/token providers and `user_tokens` are **not** used for OTP or refresh tokens.
7. `UserManager` saves on its own; any flow that also writes another module (for example create dependent + Rule change + family link) runs inside **one explicit transaction** on the shared connection.
8. The empty `MyAppDb` database and its `Init` migration are **not reused** (string keys, `dbo` schema); the module's own first migration creates the Identity tables (D2). The repo's unapplied `InitialUsersIdentity` is deleted and regenerated to match this design (D10).
9. Web and mobile both use the API's session model (`user_sessions`, refresh tokens); see D11 in the analysis.

What else is reused: Identity's `PasswordHasher<TUser>` (PBKDF2) through `UserManager`.

Three concepts that must never be merged:

| Concept | Values | Stored in |
|---|---|---|
| **UserType** | External, Internal | `users.user_type` (also `rules.user_type`: which user type a Rule applies to) |
| **LifeStage** (age) | Child 6-12, Teen 13-16, Adult 17+ | `external_user_profiles.life_stage` |
| **Rule** (business) | Child, Teen, Adult, Parent, RegistrationOfficer | `user_rule_assignments` → `rules` |

*Naming note (amendment 2026-11-28):* before the amendment the External/Internal concept was called **UserKind** (`user_kind`) and the age group was called **UserType** (`user_type`). `user_type` now means External/Internal everywhere.

---

## 4. Module 1: Platform (schema `platform`)

**Purpose:** runtime configuration, shared reference data and the shared file catalogue (`attachments`). No dependencies, so it is built first; every other module reads its settings through `Platform.Contracts`.

### platform.system_settings
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| setting_key | varchar(100) | no | PK | `key` is reserved in SQL Server |
| setting_value | nvarchar(500) | no | | |
| value_type | varchar(10) | no | | CHECK `Int, Duration, Bool, String` |
| description | nvarchar(500) | yes | | |
| created_at, updated_at | datetime2(3) | no | | |
| updated_by_user_id | uniqueidentifier | yes | | logical → users.users |
| row_version | rowversion | no | | |

**Seed (merged from both designs):**

| Key | Seed | Key | Seed |
|---|---|---|---|
| otp.expiry_seconds | 180 | session.web_timeout_seconds | 31536000 (C3) |
| otp.max_failed_attempts | 5 | session.mobile_timeout_seconds | 31536000 |
| otp.lock_minutes | 10 | terms.current_version | *to be supplied* |
| otp.max_resends | *SRS value* | pending_activation.minutes | 10 |
| login.max_failures / login.lock_minutes | 5 / 10 | add_dependent.lock_minutes | 10 |
| password_reset.max_resends | 3 | add_dependent.max_failed_attempts | *open, Q21* |
| jobs.cms_sync_interval_hours | 24 | jobs.age_check_interval_hours | 24 |
| jobs.events_sync_interval_hours | 24 | support.attachment_max_count / _max_mb | 5 / 3 |

### platform.country_calling_codes (DDL03, 63 rows)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | smallint | no | PK | |
| name_en | nvarchar(100) | no | UQ | |
| name_ar | nvarchar(100) | no | | |
| calling_code | varchar(5) | no | | e.g. `+971`; **not unique** (+1) |
| min_length, max_length | tinyint | no | | national number length; CHECK min ≤ max |
| example | varchar(20) | yes | | |
| is_default | bit | no | | filtered UQ `WHERE is_default = 1` |
| sort_order | smallint | no | | |
| is_active | bit | no | | |

Indexes: UQ `name_en`; filtered UQ `(is_default) WHERE is_default = 1`.

### platform.attachments (revision 3, 2026-12-01)
One row per uploaded file, for any module. The file itself is in object storage; this table holds its metadata. A module attaches files through its **own link table** (for example `support.ticket_attachments`), never through an `entity_type` / `entity_id` pair (section 14.2).

| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | uniqueidentifier | no | PK | app-generated sequential GUID |
| original_file_name | nvarchar(255) | no | | name as uploaded; display only |
| stored_file_name | nvarchar(255) | no | | name generated by the app (GUID + extension); never the user's name |
| file_extension | varchar(10) | no | | lower case, no dot; the allowed list is per module (application) |
| content_type | varchar(150) | no | | MIME type |
| size_bytes | bigint | no | | CHECK `> 0`; the maximum is per module (application) |
| storage_path | nvarchar(500) | no | UQ | location in object storage (was `ticket_attachments.storage_key`) |
| sha256 | binary(32) | yes | | optional content hash |
| uploaded_by_user_id | uniqueidentifier | yes | | **logical →** users.users; null = guest or system |
| uploaded_at | datetime2(3) | no | | default `SYSUTCDATETIME()`; plays the role of `created_at` |
| is_deleted | bit | no | | default `0`; soft delete |
| deleted_at | datetime2(3) | yes | | |
| deleted_by_user_id | uniqueidentifier | yes | | **logical →** users.users |

Constraints: `ck_attachments_size_bytes` (`size_bytes > 0`); `ck_attachments_soft_delete` (`(is_deleted = 0 AND deleted_at IS NULL AND deleted_by_user_id IS NULL) OR (is_deleted = 1 AND deleted_at IS NOT NULL)`).
Indexes: UQ `storage_path`; IX `(uploaded_by_user_id, uploaded_at DESC)`; filtered IX `(sha256) WHERE sha256 IS NOT NULL`; filtered IX `(deleted_at) WHERE is_deleted = 1` for the storage clean-up job.
No `updated_at` / `row_version`: the row is written once; the only later change is the soft delete.
**Contracts:** `Platform.Contracts` exposes `IAttachmentDirectory` (for example `GetAsync(attachmentId)`, which returns the metadata, or null when the row is missing or soft-deleted). Because `support.ticket_attachments.attachment_id` has **no FK** (cross-module rule 1), Support **must** call it before it inserts a link row (section 9). Any future module that links files uses the same interface.

> **بالمصري:** ده جدول عام لأي فايل بيترفع على السيستم، من أي موديول. كل صف = فايل واحد. الفايل نفسه متخزن برّه الداتابيز (object storage)، والجدول بيشيل بياناته بس: الاسم الأصلي (`original_file_name`)، الاسم اللي الأبلكيشن خزّنه بيه (`stored_file_name`)، الامتداد، النوع (`content_type`)، الحجم بالبايت، مكانه في الـ storage (`storage_path`)، والـ hash لو موجود. `uploaded_by_user_id` بيقول مين رفعه، وبيبقى NULL لو ضيف. مفيش عليه FK لإن جدول `users` في schema تانية، فالأبلكيشن هو اللي بيتأكد. المسح هنا soft delete (`is_deleted` و`deleted_at` و`deleted_by_user_id`)، يعني الصف بيتعلّم إنه اتمسح من غير ما يتشال، وبعدين job بيمسح الفايل الحقيقي من الـ storage. الموديولات التانية بتتأكد إن الفايل موجود عن طريق `IAttachmentDirectory` في `Platform.Contracts`.

---

## 5. Module 2: Users & Identity (schema `users`)

**Purpose:** every person-related fact and the single authentication infrastructure for External and Internal users (UC002-UC008): accounts, external profiles, Rules, special needs, user preferences, password, social login, OTP, lockouts, sessions, Quick Login, login audit.

### 5.1 Accounts and profiles

#### users.users (Identity user table, shared by both user types)
Origin: ASP.NET Core Identity `AspNetUsers` (`ApplicationUser : IdentityUser<Guid>`), renamed to snake_case, plus business columns. It replaces revision 1's `users` **and** `user_credentials`.

| Column | Type | Null | Key | Origin | Notes |
|---|---|---|---|---|---|
| id | uniqueidentifier | no | PK | Identity | app-generated sequential |
| user_name | nvarchar(256) | no | | Identity | always equal to `email` |
| normalized_user_name | nvarchar(256) | no | UQ | Identity | |
| email | nvarchar(256) | no | | Identity | configured NOT NULL; the only login identifier (C6) |
| normalized_email | nvarchar(256) | no | **UQ** | Identity | upper-case copy; uniqueness of the email (`RequireUniqueEmail`) |
| email_confirmed | bit | no | | Identity | |
| email_verified_at | datetime2(3) | yes | | custom | set when an OTP to this address succeeds (D6) |
| password_hash | nvarchar(max) | yes | | Identity | **NULL = social-only account** (C4) |
| password_changed_at | datetime2(3) | yes | | custom | |
| security_stamp | nvarchar(max) | yes | | Identity | changes on password change; sessions check it |
| concurrency_stamp | nvarchar(max) | yes | | Identity | Identity's concurrency token |
| phone_number | nvarchar(max) | yes | | Identity | **unused** (mobile is on the profile) |
| phone_number_confirmed | bit | no | | Identity | unused |
| two_factor_enabled | bit | no | | Identity | unused |
| lockout_end | datetimeoffset | yes | | Identity | password lockout; accepted exception to the `datetime2(3)` rule |
| lockout_enabled | bit | no | | Identity | always 1 |
| access_failed_count | int | no | | Identity | wrong passwords in a row |
| user_type | varchar(8) | no | | custom | CHECK `External, Internal` (renamed from `user_kind`) |
| first_name, last_name | nvarchar(250) | no | | custom | CHECK Arabic/English letters and spaces (G13, P1 §4.9 pattern) |
| account_status | varchar(17) | no | | custom | CHECK `Active, PendingActivation, Deactivated`, default `Active` |
| is_active | bit | no | | custom | default 1; administrative access gate |
| activation_expires_at | datetime2(3) | yes | | custom | CHECK required when `PendingActivation` |
| created_at, updated_at | datetime2(3) | no | | custom | |
| created_by_user_id, updated_by_user_id | uniqueidentifier | yes | FK → users | custom | self FK, RESTRICT |
| row_version | rowversion | no | | custom | kept next to `concurrency_stamp` (D12) |

Indexes: UQ `normalized_email`; UQ `normalized_user_name`; filtered IX `(activation_expires_at) WHERE account_status = 'PendingActivation'` for the expiry job.
Sign-in allowed only when `is_active = 1 AND account_status = 'Active'` (and, for a password, `lockout_end` is past).

#### users.external_user_profiles (1 : 0..1, External users only)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| user_id | uniqueidentifier | no | PK, FK → users | the user must have `users.user_type = 'External'` (application rule, see below) |
| date_of_birth | date | no | | not in the future (ERR017; application check) |
| teen_from_date | date | no | | **computed PERSISTED**: `DATEADD(DAY,1,DATEADD(YEAR,13,DATEADD(DAY,-1,date_of_birth)))`, 1 March rule (C1) |
| adult_from_date | date | no | | computed PERSISTED, same with 17 |
| gender | varchar(6) | yes | | CHECK `Male, Female` |
| life_stage | varchar(5) | no | | CHECK `Child, Teen, Adult`; updated by the age job (renamed from `user_type`) |
| mobile_country_id | smallint | no | | **logical →** platform.country_calling_codes.id |
| mobile_national_number | varchar(15) | no | | digits only (CHECK `NOT LIKE '%[^0-9]%'`) |
| mobile_e164 | varchar(16) | no | **UQ** | `+<code><number>`, set by the application; **unique across all accounts** (C5) |
| qr_code | char(10) BIN2 | no | UQ | CHECK `NOT LIKE '%[^A-Z0-9]%'` |
| avatar_id | smallint | yes | FK → avatars | |
| terms_version | varchar(20) | no | | (G15) |
| terms_accepted_at | datetime2(3) | no | | |
| terms_accepted_by_user_id | uniqueidentifier | no | FK → users | the user, or the guardian who created them |
| created_at, updated_at | datetime2(3) | no | | |
| row_version | rowversion | no | | |

Indexes: UQ `mobile_e164`; UQ `qr_code`; IX `(life_stage, teen_from_date)` and IX `(life_stage, adult_from_date)` for the daily age job (plain composite indexes on the persisted computed columns; filtered indexes are avoided because their rules around computed columns are restrictive); IX `(avatar_id)`.
"Has special needs" is **derived** (at least one `user_accessibility_needs` row); no separate flag. The consent to tell ilmi staff about those needs is `user_settings.notify_ilmi_special_needs`.

**External-only rule (application-enforced since the 2026-11-28 amendment).** The profile's `user_kind` column and the composite FK `(user_id, user_kind) → users(id, user_kind)` are removed, so the database no longer stops a profile being attached to an Internal user. Equivalent validation: the code that creates a profile (registration, dependent creation) checks `users.user_type = 'External'` in the same transaction, and `users.user_type` cannot be changed while a profile exists. The integrity job reports any row returned by `SELECT p.user_id FROM users.external_user_profiles p JOIN users.users u ON u.id = p.user_id WHERE u.user_type <> 'External'`. (A trigger could enforce it in SQL, but the conventions exclude triggers.)

#### users.avatars (lookup, 5 rows)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | smallint | no | PK | |
| code | varchar(40) | no | UQ | |
| name_en | nvarchar(100) | no | | |
| name_ar | nvarchar(100) | yes | | Arabic names not provided (Q25) |
| image_key | nvarchar(250) | no | | static asset key |
| sort_order | smallint | no | | |
| is_active | bit | no | | |

#### users.disability_types (lookup, DDL02, 4 rows)
`id smallint PK`, `code varchar(40) UQ`, `name_en nvarchar(100)`, `name_ar nvarchar(100)`, `sort_order smallint`, `is_active bit` (all NOT NULL).

#### users.user_accessibility_needs (declared special needs, many-to-many)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| user_id | uniqueidentifier | no | PK, FK → external_user_profiles.user_id | CASCADE |
| disability_type_id | smallint | no | PK, FK → disability_types | RESTRICT |
| created_at | datetime2(3) | no | | |

Index: IX `(disability_type_id)`. Not related to frontend accessibility *display modes*, which are not stored.

#### users.user_settings (1 : 0..1, every user)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| user_id | uniqueidentifier | no | PK, FK → users | |
| language | char(2) | no | | CHECK `ar, en` |
| marketing_emails_opt_in | bit | no | | default 0 (G14) |
| newsletter_opt_in | bit | no | | default 0 (G14) |
| notify_ilmi_special_needs | bit | no | | default 0; consent that ilmi staff may be told about the user's declared special needs. Moved from `external_user_profiles` (2026-11-28). Meaningful only for External users; stays 0 for Internal users |
| created_at, updated_at | datetime2(3) | no | | |
| row_version | rowversion | no | | |

Account and security emails ignore the email flags (decided by the template category, see Notifications).
The row is optional (1 : 0..1). A missing row means every default above (all flags 0). Registration of an External user creates the row, so `notify_ilmi_special_needs` from the registration form has a place to be stored.

### 5.2 Rules

#### users.rules (lookup, 5 rows)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | smallint | no | PK | |
| code | varchar(30) | no | UQ | `Child, Teen, Adult, Parent, RegistrationOfficer` |
| name_en | nvarchar(100) | no | | |
| name_ar | nvarchar(100) | yes | | |
| user_type | varchar(8) | no | | CHECK `External, Internal`: the user type the Rule applies to (added 2026-11-28) |
| is_age_based | bit | no | | |
| age_from | tinyint | yes | | inclusive age in years; see `CK_rules_age_range` (added 2026-11-28) |
| age_to | tinyint | yes | | inclusive age in years; see `CK_rules_age_range` (added 2026-11-28) |
| sort_order | smallint | no | | |
| is_active | bit | no | | |

Constraints:

```sql
CONSTRAINT CK_rules_user_type CHECK (user_type IN ('External', 'Internal')),
CONSTRAINT CK_rules_age_range CHECK (
     (is_age_based = 1 AND age_from IS NOT NULL AND age_to IS NOT NULL AND age_from <= age_to)
  OR (is_age_based = 0 AND age_from IS NULL     AND age_to IS NULL)
)
```

Seed: Child `External` 6-12, Teen `External` 13-16, Adult `External` 17-120 (120 = open-ended upper bound, because the CHECK requires `age_to`), Parent `External` (no ages), RegistrationOfficer `Internal` (no ages). See [db-seed-data.md](db-seed-data.md) 2.2.
The age bounds must agree with the persisted columns `teen_from_date` (13) and `adult_from_date` (17) on `external_user_profiles`, which hard-code the same ages. Changing a bound needs a migration that changes both.
Not enforced by the database: that a user's assigned Rule has the same `user_type` as the user (`user_rule_assignments` has no `user_type` column). The application checks it on every assignment and the integrity job reports mismatches.

#### users.user_rule_assignments (current Rule)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| user_id | uniqueidentifier | no | **PK**, FK → users | one current Rule per user |
| rule_id | smallint | no | FK → rules | |
| assigned_at | datetime2(3) | no | | |
| assigned_by_user_id | uniqueidentifier | yes | FK → users | null = system |

Index: IX `(rule_id)`. If Q17 later allows several Rules, the PK becomes `(user_id, rule_id)`: one migration.

#### users.user_rule_history (append-only)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | bigint IDENTITY | no | PK | |
| user_id | uniqueidentifier | no | FK → users | |
| from_rule_id | smallint | yes | FK → rules | null on first assignment |
| to_rule_id | smallint | no | FK → rules | |
| reason | varchar(30) | no | | CHECK `Registered, DependentAdded, LastDependentUnlinked, AgeTransition, OfficerAssigned, OfficerRemoved` |
| related_family_link_id | uniqueidentifier | yes | | **logical →** family.family_links.id |
| changed_at | datetime2(3) | no | | |
| changed_by_user_id | uniqueidentifier | yes | FK → users | null = system |

Index: IX `(user_id, changed_at DESC)`.

### 5.3 Authentication

*Revision 1's `users.user_credentials` is removed: its columns are now `users.password_hash`, `password_changed_at`, `access_failed_count`, `lockout_end` (D4).*

#### users.user_logins (Google / Apple; Identity logins table)
Origin: ASP.NET Core Identity `AspNetUserLogins` (custom `IdentityUserLogin<Guid>` subclass), renamed to snake_case. It replaces revision 1's `external_logins`.

| Column | Type | Null | Key | Origin | Notes |
|---|---|---|---|---|---|
| login_provider | nvarchar(128) | no | PK part 1 | Identity | CHECK `Google, Apple` |
| provider_key | nvarchar(128) | no | PK part 2 | Identity | provider's permanent user id (`sub`) |
| provider_display_name | nvarchar(max) | yes | | Identity | unused |
| user_id | uniqueidentifier | no | FK → users (RESTRICT), **UQ** | Identity | one social identity per account (C4, D5) |
| provider_email | nvarchar(254) | no | | custom | |
| is_private_relay | bit | no | | custom | Apple relay address |
| created_at | datetime2(3) | no | | custom | |
| last_used_at | datetime2(3) | yes | | custom | |

Indexes: PK `(login_provider, provider_key)`; UQ `(user_id)`.

#### Identity tables with no revision 1 equivalent (empty in Phase 1)
| Table | Origin | Columns | Keys | Purpose |
|---|---|---|---|---|
| users.roles | `AspNetRoles` | `id uniqueidentifier`, `name nvarchar(256) NULL`, `normalized_name nvarchar(256) NULL`, `concurrency_stamp nvarchar(max) NULL` | PK id; filtered UQ `normalized_name` | Future **security** roles only, never business Rules (D9) |
| users.user_roles | `AspNetUserRoles` | `user_id`, `role_id` | PK (user_id, role_id); FKs RESTRICT; IX role_id | Security role membership |
| users.role_claims | `AspNetRoleClaims` | `id int IDENTITY`, `role_id`, `claim_type nvarchar(max) NULL`, `claim_value nvarchar(max) NULL` | PK id; FK role_id RESTRICT | Permissions per role |
| users.user_claims | `AspNetUserClaims` | `id int IDENTITY`, `user_id`, `claim_type NULL`, `claim_value NULL` | PK id; FK user_id RESTRICT | Required by Identity; unused |
| users.user_tokens | `AspNetUserTokens` | `user_id`, `login_provider nvarchar(128)`, `name nvarchar(128)`, `value nvarchar(max) NULL` | PK (user_id, login_provider, name); FK RESTRICT | Required by Identity; **not** used for OTP or refresh tokens |

#### users.otp_challenges (email OTP)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | uniqueidentifier | no | PK | |
| purpose | varchar(25) | no | | CHECK `Registration, Login, PasswordReset, DependentCreation, EmailChange` |
| target_email | nvarchar(254) | no | | new address for `EmailChange`; child's address for `DependentCreation` |
| user_id | uniqueidentifier | yes | FK → users | null before the account exists |
| initiated_by_user_id | uniqueidentifier | yes | FK → users | guardian who enters the code |
| code_hash | binary(32) | no | | HMAC-SHA-256 |
| expires_at | datetime2(3) | no | | |
| attempt_count, resend_count | tinyint | no | | default 0 |
| consumed_at | datetime2(3) | yes | | single use |
| pending_payload | varbinary(max) | yes | | **encrypted** form data; cleared on use |
| created_at | datetime2(3) | no | | |

Indexes: IX `(target_email, purpose, created_at DESC)`; IX `(expires_at)` for purging; IX `(user_id)`.

#### users.verification_lockouts (no FK by design)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| scope | varchar(20) | no | PK | CHECK `OtpEmail, AddDependent`. **All OTP purposes share `OtpEmail`** (C2) |
| scope_key | varchar(64) | no | PK | hex SHA-256 of the normalised email (`OtpEmail`) or of the Parent's user id (`AddDependent`) |
| failed_count | tinyint | no | | reset on success or lock expiry |
| last_failed_at | datetime2(3) | yes | | |
| locked_until | datetime2(3) | yes | | |
| updated_at | datetime2(3) | no | | |

Index: IX `(locked_until)` for purging.

#### users.user_sessions
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | uniqueidentifier | no | PK | |
| user_id | uniqueidentifier | no | FK → users | |
| client_type | varchar(6) | no | | CHECK `Web, Mobile` |
| device_id | varchar(100) | yes | | null for web |
| refresh_token_hash | binary(32) | no | UQ | |
| issued_at | datetime2(3) | no | | |
| last_used_at | datetime2(3) | no | | |
| expires_at | datetime2(3) | no | | sliding: `last_used_at + session.<client>_timeout_seconds` (C3, default one year) |
| revoked_at | datetime2(3) | yes | | |
| revoked_reason | varchar(30) | yes | | CHECK `UserLogout, PasswordChanged, SystemRevoked` |

Indexes: UQ `refresh_token_hash`; filtered IX `(user_id) WHERE revoked_at IS NULL`; IX `(expires_at)`.

#### users.quick_login_registrations (mobile, device-bound key)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | uniqueidentifier | no | PK | |
| user_id | uniqueidentifier | no | FK → users | |
| device_id | varchar(100) | no | | filtered UQ `WHERE is_enabled = 1` (one user per device) |
| platform | varchar(7) | no | | CHECK `iOS, Android` |
| public_key | varbinary(512) | no | | SubjectPublicKeyInfo; **no PIN stored** (G10) |
| key_algorithm | varchar(10) | no | | e.g. `ES256` |
| key_fingerprint | binary(32) | no | UQ | |
| challenge_nonce | binary(32) | yes | | one-time |
| challenge_expires_at | datetime2(3) | yes | | |
| is_enabled | bit | no | | CHECK `(is_enabled = 1 AND revoked_at IS NULL) OR (is_enabled = 0 AND revoked_at IS NOT NULL)` |
| enabled_at | datetime2(3) | no | | |
| last_used_at | datetime2(3) | yes | | |
| revoked_at | datetime2(3) | yes | | |
| revoked_reason | varchar(25) | yes | | CHECK `UserDisabled, PasswordChanged, ReplacedByOtherUser, SystemRevoked` |

Indexes: filtered UQ `(device_id) WHERE is_enabled = 1`; UQ `key_fingerprint`; IX `(user_id)`.

#### users.login_audit (append-only, high volume)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | bigint IDENTITY | no | PK | |
| user_id | uniqueidentifier | yes | FK → users | null when the user is unknown |
| login_method | varchar(12) | no | | CHECK `PasswordOtp, Google, Apple, QuickLogin` |
| outcome | varchar(30) | no | | CHECK `Success, InvalidCredentials, InvalidOtp, Locked, Inactive, SocialEmailExists, ...` |
| email_masked | nvarchar(254) | yes | | masked per NFR |
| client_type | varchar(6) | no | | `Web, Mobile` |
| device_id | varchar(100) | yes | | |
| ip_address | varchar(45) | yes | | **pending Q16** (keep nullable until the logging policy is set) |
| occurred_at | datetime2(3) | no | | |

Indexes: IX `(user_id, occurred_at DESC)`; IX `(occurred_at)` for retention purges.

---

## 6. Module 3: Notifications (schema `notifications`)

**Purpose:** in-app notification centre and the outbound email/SMS/push outbox. Used by Users & Identity (OTP, generated password) and Family, so it comes right after them.

#### notifications.notification_templates (lookup)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| code | varchar(20) | no | PK | `MSG001`… |
| category | varchar(12) | no | | CHECK `Account, Security, Marketing, Newsletter`. `Account`/`Security` are mandatory and ignore opt-outs (G14) |
| shows_in_app | bit | no | | creates an in-app notification |
| description | nvarchar(250) | yes | | |
| is_active | bit | no | | |
| created_at, updated_at | datetime2(3) | no | | |

Template **texts** (ar/en) live in application resources, not in the database (nothing in scope edits them).

#### notifications.notifications (in-app centre)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | bigint IDENTITY | no | PK | |
| user_id | uniqueidentifier | no | | **logical →** users.users.id |
| template_code | varchar(20) | no | FK → notification_templates | |
| parameters_json | nvarchar(max) | yes | | CHECK ISJSON; **never secrets** (no generated password) |
| is_read | bit | no | | default 0 |
| read_at | datetime2(3) | yes | | |
| deleted_at | datetime2(3) | yes | | Delete / Clear All (soft) |
| created_at | datetime2(3) | no | | |

Indexes: filtered IX `(user_id, created_at DESC) WHERE deleted_at IS NULL`; filtered IX `(user_id) WHERE is_read = 0 AND deleted_at IS NULL`.

#### notifications.notification_deliveries (outbox, 1 notification : N deliveries)
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | bigint IDENTITY | no | PK | |
| notification_id | bigint | yes | FK → notifications | SET NULL; null for OTP/password emails |
| user_id | uniqueidentifier | yes | | **logical →** users.users.id |
| template_code | varchar(20) | no | FK → notification_templates | |
| channel | varchar(5) | no | | CHECK `Email, Sms, Push` |
| recipient_masked | nvarchar(254) | no | | the real address is inside the encrypted payload |
| payload_encrypted | varbinary(max) | yes | | ciphertext; cleared after `Sent` |
| status | varchar(8) | no | | CHECK `Pending, Sent, Failed` |
| attempt_count | tinyint | no | | default 0 |
| next_attempt_at | datetime2(3) | yes | | |
| sent_at | datetime2(3) | yes | | |
| last_error | nvarchar(500) | yes | | |
| provider_message_id | varchar(100) | yes | | |
| created_at | datetime2(3) | no | | |

Indexes: IX `(status, next_attempt_at)`; IX `(notification_id)`; IX `(user_id, created_at DESC)`.

#### notifications.push_device_tokens (**Conditional**: needs a push provider, Q13)
`id uniqueidentifier PK`, `user_id uniqueidentifier` (**logical →** users), `device_id varchar(100)`, `platform varchar(7)` (`iOS, Android`), `token nvarchar(500)`, `is_active bit`, `created_at`, `last_seen_at NULL`.
Indexes: UQ `(user_id, device_id)`; IX `(token)`.

---

## 7. Module 4: Family (schema `family`)

**Purpose:** guardian-to-dependent links with history (UC013-UC016). It needs users and Rules, so it is built after Users & Identity.

#### family.family_links
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | uniqueidentifier | no | PK | |
| guardian_user_id | uniqueidentifier | no | | **logical →** users.users.id; CHECK `<> dependent_user_id` |
| dependent_user_id | uniqueidentifier | no | | **logical →** users.users.id |
| status | varchar(8) | no | | CHECK `Active, Unlinked` |
| link_method | varchar(10) | no | | CHECK `Created, QrScan, ManualCode` |
| linked_at | datetime2(3) | no | | |
| unlinked_at | datetime2(3) | yes | | CHECK `(status = 'Active') = (unlinked_at IS NULL)` |
| unlinked_by_user_id | uniqueidentifier | yes | | **logical →** users |
| unlink_reason | varchar(20) | yes | | CHECK `GuardianUnlinked, SelfUnlinked` |
| created_at, updated_at | datetime2(3) | no | | |
| created_by_user_id, updated_by_user_id | uniqueidentifier | yes | | **logical →** users |
| row_version | rowversion | no | | |

Indexes: **filtered UQ `(guardian_user_id, dependent_user_id) WHERE status = 'Active'`** (ERR014, allows re-link); IX `(guardian_user_id, status)`; IX `(dependent_user_id, status)`.
No cap on guardians or dependents. Guardian edit rights depend only on an active link (G5/G6).

---

## 8. Module 5: Cms (schema `cms`)

**Purpose:** local read cache of the external CMS (pages, exhibitions, updates) plus the Home-page events (G8) and the onboarding log. Independent of the other modules apart from one logical user reference.
Sync: a Worker job runs every 24 h (configurable) under a single-runner lock, matches on `source_id`, skips unchanged rows by `source_hash`, un-publishes rows missing from the source and keeps the last good cache on failure. **Run state lives in the external job database**, so there is no `sync_runs` table.

Every cache root table has: `source_id` (UQ), `source_hash varchar(64)`, `is_published bit`, `source_updated_at datetime2(3) NULL`, `fetched_at datetime2(3)`. Translation tables: PK `(parent_id, locale)`, `locale char(2)` CHECK `ar, en`, FK CASCADE.

| Table | Columns (besides the common cache columns) | Keys / indexes |
|---|---|---|
| **content_pages** | `page_key varchar(50)`, `locale char(2)`, `payload nvarchar(max)` CHECK ISJSON | PK `(page_key, locale)` (no `source_id`) |
| **exhibition_nodes** | `id uniqueidentifier`, `parent_id uniqueidentifier NULL`, `node_type varchar(8)` (`Wing, Gallery, Cluster`, provisional), `sort_order smallint` | PK id; FK parent_id → exhibition_nodes (RESTRICT); IX (parent_id) |
| **exhibition_node_translations** | `node_id`, `locale`, `name nvarchar(250)` | PK (node_id, locale) |
| **exhibitions** | `id`, `node_id NULL`, `category varchar(7) NULL` (provisional), `image_url`, `video_url nvarchar(500) NULL`, `availability_from/to date NULL`, `is_trending bit`, `trending_order int NULL`, `target_age_min/max tinyint NULL`, `sort_order smallint` | PK id; FK node_id → exhibition_nodes; IX (is_published, node_id); filtered IX (trending_order) WHERE is_trending = 1 |
| **exhibition_translations** | `exhibition_id`, `locale`, `name nvarchar(250)`, `description`, `location`, `price`, `target_audience`, `duration`, `disclaimer` (nvarchar(max) NULL) | PK (exhibition_id, locale) |
| **update_categories** | `id smallint`, `name_en`, `name_ar nvarchar(100)` | PK id; UQ source_id |
| **updates** | `id`, `update_type varchar(12)` (`News, Announcement`), `category_id smallint`, `image_url NULL`, `published_at` | PK id; FK category_id; IX (is_published, published_at DESC) |
| **update_translations** | `update_id`, `locale`, `title nvarchar(250)`, `brief`, `body nvarchar(max)` | PK (update_id, locale) |
| **events** *(tentative, Q2)* | `id`, `source_system varchar(50)`, `starts_at`, `ends_at`, `image_url NULL`, `raw_payload nvarchar(max)` CHECK ISJSON | PK id; **UQ (source_system, source_id)**; IX (is_published, starts_at) |
| **event_translations** *(tentative)* | `event_id`, `locale`, `title nvarchar(250)`, `description nvarchar(max) NULL` | PK (event_id, locale) |
| **onboarding_completions** | `id bigint IDENTITY`, `user_id uniqueidentifier NULL` (**logical →** users; null = guest), `device_id varchar(100)`, `platform varchar(7) NULL`, `completed_at` | PK id; IX (device_id); IX (user_id). Application data, not cache; mobile only (G12) |

---

## 9. Module 6: Support (schema `support`)

**Purpose:** Contact Us tickets (web, UC019). Submit-only in Phase 1. It depends on nothing at runtime except optional user ids and the Platform file catalogue (`platform.attachments`, through `IAttachmentDirectory`), so it is built last.

#### support.ticket_types (DDL01, 5 rows)
`id smallint PK`, `code varchar(30) UQ`, `name_en`, `name_ar nvarchar(100)`, `sort_order smallint`, `is_active bit`.

#### support.ticket_statuses (lookup, extensible lifecycle)
`code varchar(30) PK` (seed `Submitted` only), `name_en`, `name_ar nvarchar(100)`, `sort_order smallint`, `is_active bit`.

#### support.support_tickets
| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| id | uniqueidentifier | no | PK | |
| ticket_number | int | no | UQ | default `NEXT VALUE FOR support.ticket_number_seq`; CHECK `BETWEEN 10000 AND 99999` |
| ticket_type_id | smallint | no | FK → ticket_types | |
| status_code | varchar(30) | no | FK → ticket_statuses | default `Submitted` |
| user_id | uniqueidentifier | yes | | **logical →** users; null = guest |
| first_name, last_name | nvarchar(250) | no | | contact snapshot; same name rule (G13) |
| email | nvarchar(254) | no | | |
| mobile_country_id | smallint | no | | **logical →** platform.country_calling_codes |
| mobile_national_number | varchar(15) | no | | not unique |
| title | nvarchar(100) | yes | | Deferred (Q15) |
| description | nvarchar(2500) | no | | |
| submitted_at | datetime2(3) | no | | |
| created_at, updated_at | datetime2(3) | no | | |
| row_version | rowversion | no | | |

Sequence `support.ticket_number_seq`: `START WITH 10000 MINVALUE 10000 MAXVALUE 99999 NO CYCLE` (fails safely when exhausted, Q3). Indexes: UQ `ticket_number`; IX `(user_id, submitted_at DESC)`; IX `(email)`.

#### support.ticket_attachments
**Link table since revision 3.** Links a ticket to files in `platform.attachments`. The file metadata (name, extension, type, size, hash, storage location) moved to `platform.attachments` (section 4).

| Column | Type | Null | Key | Notes |
|---|---|---|---|---|
| ticket_id | uniqueidentifier | no | PK (1 of 2), FK → support_tickets | CASCADE |
| attachment_id | uniqueidentifier | no | PK (2 of 2), UQ | **logical →** platform.attachments (no FK); one file belongs to one ticket only |
| attachment_no | tinyint | no | | CHECK 1-5; UQ (ticket_id, attachment_no) enforces max 5 |
| created_at | datetime2(3) | no | | when the file was linked |

Keys and indexes: PK `(ticket_id, attachment_id)`; UQ `(attachment_id)`; UQ `(ticket_id, attachment_no)`; `CK_ticket_attachments_attachment_no` (`BETWEEN 1 AND 5`).
Delete: deleting a ticket cascades to its link rows only. The `platform.attachments` rows stay; Support soft-deletes them through `Platform.Contracts` (tickets are not deleted in Phase 1).
**Checks done by the application before a link row is inserted** (2-4 were database constraints before revision 3):
1. `IAttachmentDirectory.GetAsync(attachmentId)` returns a row that is not soft-deleted. This replaces the missing FK.
2. `file_extension` is one of `jpg, jpeg, png, pdf, pptx, doc, docx` (G11) and `size_bytes <= support.attachment_max_mb` (3 MB).
3. At most `support.attachment_max_count` (5) files per ticket. The `attachment_no` CHECK still guards this in the database.
4. The same `sha256` is not already linked to the same ticket (was UQ `(ticket_id, sha256)`).

> **بالمصري:** الجدول ده بقى "جدول ربط" وبس: بيقول الفايل الفلاني تبع التذكرة الفلانية. بيانات الفايل نفسها اتنقلت لـ `platform.attachments`. `ticket_id` عليه FK عادي لإنه في نفس الـ schema، ولو التذكرة اتمسحت صفوف الربط بتتمسح معاها (CASCADE). `attachment_id` من غير FK لإنه بيشاور على schema تانية، وعشان كده Support لازم الأول يسأل Platform عن طريق `IAttachmentDirectory`: "الفايل ده موجود ومش ممسوح؟". `attachment_no` هو رقم الفايل من 1 لـ 5، ولسه بيمنع إن التذكرة يبقى ليها أكتر من 5 فايلات. الـ UQ على `attachment_id` معناه إن الفايل الواحد ميتربطش بتذكرتين. أما قيود الامتدادات والـ 3 ميجا ومنع تكرار نفس الفايل في نفس التذكرة، فدي بقت شغل الأبلكيشن.

---

## 10. Implementation order (one EF Core migration per module)

| Step | Module | Why here | First migration |
|---|---|---|---|
| 1 | **Platform** | No dependencies. Settings (OTP, lock and session limits) and the country list are needed by registration and login validation. Smallest module, so it proves the per-module DbContext, schema and history-table setup. | `InitialPlatform` + seed |
| 2 | **Users & Identity** | Core of the system; every other module references `users.id`. Its only outward reference (country) is already seeded. | `InitialUsersIdentity` (Identity tables renamed to snake_case + custom tables) + lookup seeds (avatars, disability types, rules) |
| 3 | **Notifications** | Registration, OTP and the generated password need email delivery before any end-to-end flow works. | `InitialNotifications` + templates |
| 4 | **Family** | Needs users, Rules (Adult ↔ Parent) and notifications. | `InitialFamily` |
| 5 | **Cms** | Independent read model; needed for Home, Explore and Onboarding. Events stay tentative until Q2 is answered. | `InitialCms` |
| 6 | **Support** | Independent and web only; Q15 details may still change. | `InitialSupport` + sequence + lookups |

Because no FK crosses a schema, migrations can be **applied** in any order. The order above is the **build and feature** order.
Each migration is generated per context, for example:

```text
dotnet ef migrations add InitialPlatform --context PlatformDbContext \
  --project src/Modules/Platform/Ilmi.Modules.Platform.Infrastructure \
  --startup-project src/Host/Ilmi.Api --output-dir Persistence/Migrations
```

with `MigrationsHistoryTable("__EFMigrationsHistory", "<schema>")` and `HasDefaultSchema("<schema>")` in each context.

---

## 11. Decisions and differences from the two originals

| # | Decision | vs DD | vs P1 | Why |
|---|---|---|---|---|
| F1 | Six modules, schema per module, logical cross-module references by Id | same | **new** (P1 is flat) | Required for module-by-module build and low coupling |
| F2 | Mobile **globally unique** via `mobile_e164` | **changed** (DD let children share) | same | P1's C5 is a confirmed, later decision; it also removes DD's Child → Teen conflict (Q20) |
| F3 | Mobile country by `mobile_country_id` (logical Id), plus `mobile_e164` | changed (DD stored text code) | changed (P1 had a physical FK) | Prefer Id references and no cross-schema FK; E164 handles shared +1 |
| F4 | Parent is a stored **Rule** with history | same | **changed** (P1 derived) | Documented skeleton decision; supports RegistrationOfficer and audit; P1's derivation becomes an integrity check |
| F5 | `user_rule_assignments` PK is `user_id` only | simplified (DD had PK (user_id, rule_id) + UQ user_id) | n/a | Same guarantee with one key; a one-line PK change if Q17 allows several Rules |
| F6 | Password and social in separate tables; lock counters on `user_credentials`; UQ `external_logins(user_id)`. **Revision 2:** password and lock counters on the Identity `users` row; social in `user_logins` with UQ `(user_id)` kept (see F22) | same, plus one provider per account | changed (P1 had columns on users) | Normalised; fits Internal users; enforces C4 |
| F7 | Terms version, accepted at and **by** on the external profile | **added** | same | G15 |
| F8 | Persisted computed `teen_from_date` / `adult_from_date` with `(life_stage, date)` indexes (column named `user_type` before 2026-11-28) | **added** | same | Correct 29 February handling and an indexable age job (C1) |
| F9 | `marketing_emails_opt_in`, `newsletter_opt_in` in `user_settings`; template `category` decides what is mandatory | **changed** (DD had one flag + newsletter on profile) | moved from users to user_settings; `is_mandatory` derived from category | G14; one place for preferences; no redundant flag |
| F10 | OTP lock: `verification_lockouts(scope, scope_key)` with one `OtpEmail` scope for all purposes | **changed** (DD keyed by purpose) | generalised | C2 (lock across purposes) plus DD's Add Dependent lock in one table; key is a hash, not a plain email |
| F11 | Sessions: `expires_at` NOT NULL, sliding, configurable (default one year) | **changed** | same | C3 |
| F12 | Quick Login with a public key; push tokens and onboarding in their own modules | same | **changed** (P1 `devices`) | Security plus module ownership |
| F13 | Frontend accessibility modes **not stored** | same | **removed** `accessibility_settings` tables | DD's confirmed decision; P1 G9 needs re-confirming for logged-in users (Q-F2) |
| F14 | `notification_templates` lookup; `notifications.deleted_at`; `recipient_masked` + encrypted payload | **added** | template kept; deliveries extended with DD's retry columns | G14, Delete/Clear All, no clear-text recipient at rest |
| F15 | Ticket number sequence 10000-99999; `ticket_statuses` lookup; extension CHECK | **added** | same | G11 resolved five digits |
| F16 | `events` + `event_translations` inside **Cms**; no `event_sync_runs` | **added** | moved; translations instead of `_en`/`_ar`; run table removed | G8; job state is external (DD); one translation pattern |
| F17 | `source_hash` on every cache root | extended (DD had it on pages only) | n/a | DD's own sync rule ("skip unchanged by hash") needs it |
| F18 | `login_audit`: `email_masked` added; `ip_address` nullable; no user agent | changed | changed | Useful for support; privacy pending Q16 |
| F19 | `*_user_id` naming for every user reference | **renamed** (`created_by` → `created_by_user_id`) | same | Clear and consistent |
| F20 | PascalCase enum values; app-generated GUIDs (no `NEWSEQUENTIALID()` default) | same | changed | Matches C# enums and EF Core |
| F21 | `has_special_needs` flag dropped (derived) | n/a | removed | Avoid two sources of truth |
| F22 | ~~No ASP.NET Core Identity stores~~ **Revision 2:** hybrid Identity (user, password, lockout, social logins, future roles from Identity; everything else custom); `user_credentials` and `external_logins` replaced by `users` columns and `user_logins` | changed | changed | Section 3; [db-identity-reuse-analysis.md](db-identity-reuse-analysis.md) |
| F23 | `users.email_verified_at` | **added** | same | Distinguishes internal accounts created by staff |
| F24 | **Amendment 2026-11-28:** `users.user_kind` → `user_type`; profile `user_type` → `life_stage`; profile `user_kind` and the composite FK removed (External-only becomes an application rule) | changed | changed | Requested naming; section 13 |
| F25 | **Amendment 2026-11-28:** `notify_ilmi_special_needs` moved from the profile to `user_settings` | changed | changed | All user consents and preferences in one table |
| F26 | **Amendment 2026-11-28:** `rules.user_type`, `age_from`, `age_to` with `CK_rules_age_range` | **added** | **added** | Rule data describes its own scope and age band; Rules stay custom, not Identity roles |
| F27 | **Revision 3 (2026-12-01):** general `platform.attachments`; `support.ticket_attachments` becomes a link table; one link table per owning entity (no polymorphic `entity_type` / `entity_id`) | **changed** | **changed** | Reusable file metadata for future modules; link tables keep real FKs and per-module rules (section 14) |

---

## 12. Decisions and assumptions (all confirmed 2026-11-26)

Every item below was confirmed as written. Where an item was phrased as a question, the confirmed answer is the design's default: no Rule is assigned to Internal users for now (Q-F9), and events stay in Cms (Q-F4).

| # | Question / assumption |
|---|---|
| Q-F1 | **Mobile uniqueness:** P1 (C5) says unique across all accounts, including children; DD (D9) let children share. The final design follows **C5**. Confirm. |
| Q-F2 | **Accessibility display modes:** DD says frontend only (not stored); P1 stores per-user combinations. The final design does **not** store them. Confirm, or the two P1 tables go back into Users & Identity. |
| Q-F3 | **Parent:** stored Rule (DD) rather than derived (P1). Confirm. |
| Q-F4 | **Events (G8):** placed in Cms as a tentative cache table, since the source is unknown (Q2). Should it be its own module later? |
| Q-F5 | **Dependent creation:** the account row is created after the Parent enters the OTP, then stays `PendingActivation` until first activation (10 minutes). Confirm the combination of P1 and DD. |
| Q-F6 | ~~**ASP.NET Core Identity:** not using `AspNetUsers`/`IdentityDbContext`; only the password hasher.~~ **Superseded on 2026-11-26** by the hybrid decision (D1-D12 in [db-identity-reuse-analysis.md](db-identity-reuse-analysis.md)). |
| Q-F7 | **Login audit:** store `ip_address` (nullable) or not at all until Q16? User agent is dropped. |
| Q-F8 | **Session lifetime** NOT NULL with a one-year default (C3) replaces DD's "until logout". Confirm. |
| Q-F9 | **Internal users:** no profile table and no security roles yet (DD Q30/Q31). Do Internal users get a Rule (for example RegistrationOfficer)? |
| A1 | Template texts live in application resources, not the database. |
| A2 | `country_calling_codes.id` values are stable after seeding (other modules store them). |
| A3 | Still open from the source documents: Q15 and Q16 (deferred), Q17-Q33 (DD), and Q1-Q5 (P1). None of them blocks the first migration of Platform or Users & Identity. |

---

## 13. Revision 2 amendment (2026-11-28): schema changes

Business Rules stay in the custom `rules` / `user_rule_assignments` / `user_rule_history` tables. Nothing in this amendment touches the Identity tables `roles`, `user_roles` or `role_claims`, which remain for future security roles only (section 3, rule 4).

### 13.1 Changes

| # | Table | Change | Constraints and keys affected |
|---|---|---|---|
| R2-1 | `users.users` | `user_kind` renamed to `user_type` (same type `varchar(8)`, same values `External, Internal`) | CHECK renamed to `CK_users_user_type`. The alternate key `(id, user_kind)` is **dropped**: its only purpose was the profile FK, which is removed in R2-2 |
| R2-2 | `users.external_user_profiles` | `user_kind` **removed** | Composite FK `(user_id, user_kind) → users(id, user_kind)` and the `= 'External'` default/CHECK are dropped. The plain FK `user_id → users.id` stays. External-only becomes an application rule plus an integrity-job check (section 5.1) |
| R2-3 | `users.external_user_profiles` | `user_type` renamed to `life_stage` (same type `varchar(5)`, same values `Child, Teen, Adult`) | CHECK renamed to `CK_external_user_profiles_life_stage`; indexes renamed to `IX_external_user_profiles_life_stage_teen_from_date` and `..._life_stage_adult_from_date` |
| R2-4 | `users.external_user_profiles` → `users.user_settings` | `notify_ilmi_special_needs` (`bit NOT NULL DEFAULT 0`) moved | `user_settings` already existed (1 : 0..1 with `users`, PK/FK `user_id`), so the relationship to the user is unchanged; no new table |
| R2-5 | `users.rules` | `user_type varchar(8) NOT NULL` added | `CK_rules_user_type CHECK (user_type IN ('External','Internal'))` |
| R2-6 | `users.rules` | `age_from tinyint NULL`, `age_to tinyint NULL` added | `CK_rules_age_range`: both present (and `age_from <= age_to`) when `is_age_based = 1`; both NULL when `is_age_based = 0` |

### 13.2 Migration notes

**No migration is written for this amendment** (decided 2026-11-28). The repo's `InitialUsersIdentity` was never applied and is deleted and regenerated anyway (D10), so the amended schema goes straight into the regenerated migration. No existing database is upgraded and no data is moved: a database built from the pre-amendment schema (for example a developer database) is dropped and re-created from the regenerated migration.

In EF: rename the C# properties (`User.UserKind` → `UserType`, profile `UserType` → `LifeStage`; the enums follow), move `NotifyIlmiSpecialNeeds` to the `UserSettings` entity, remove the alternate key / `HasPrincipalKey` configuration, add the three `Rule` properties with `HasCheckConstraint("CK_rules_user_type", ...)` and `HasCheckConstraint("CK_rules_age_range", ...)`, and update the `rules` `HasData` seed ([db-seed-data.md](db-seed-data.md) 2.2).

**Checks on the regenerated schema:** inserting a `rules` row with `is_age_based = 1` and a NULL `age_to` fails; with `is_age_based = 0` and a non-NULL `age_from` fails; `age_from > age_to` fails; `rules.user_type = 'Staff'` fails; `external_user_profiles` has no `user_kind` or `notify_ilmi_special_needs` column; `users` has no `(id, user_kind)` alternate key; the integrity query in section 5.1 returns no rows.

### 13.3 Assumptions and open points

A4, A6, A7 and A8 were **confirmed as written on 2026-11-28**. A5 was withdrawn the same day (no migration, so no data is moved).

| # | Item |
|---|---|
| A4 | **Adult has no upper age**, but `CK_rules_age_range` requires `age_to` for age-based Rules. Seeded as `120`, meaning "no upper limit". Alternative if preferred: allow `age_to` NULL for the oldest band (the CHECK would then only require `age_from`). |
| A5 | ~~Default language for `user_settings` rows created by a data move.~~ **Withdrawn:** there is no migration and no data move (13.2). Registration of an External user creates the `user_settings` row with the language the user chose. |
| A6 | Parent is seeded `External`, RegistrationOfficer `Internal`. This does not change Q-F9 (no Rule is assigned to Internal users for now); it only records whom the Rule is for. |
| A7 | The DB no longer guarantees "profile only for External users" (R2-2) or "Rule `user_type` = user `user_type`". Both are application rules checked by the integrity job. If a DB guarantee is wanted again without the removed column, the options are a trigger (against the conventions) or adding `user_type` back to the child table. |
| A8 | `rules.age_from`/`age_to` duplicate the 13 and 17 hard-coded in the computed columns `teen_from_date`/`adult_from_date`. They must be changed together. |

---

## 14. Revision 3 (2026-12-01): general attachments — change log

> **بالمصري، باختصار:** عملنا جدول عام للفايلات اسمه `platform.attachments` أي موديول يقدر يستخدمه، و`support.ticket_attachments` بقى جدول ربط بين التذكرة والفايل. السبب إن بيانات الفايل (الاسم، النوع، الحجم، المكان، الـ hash، مين رفعه) هي هي في أي مكان، فبدل ما كل موديول يعمل نسخة منها، بنكتبها مرة واحدة. والقاعدة "مفيش FK بين schemas" فضلت زي ما هي: الربط بين Support وPlatform logical، والأبلكيشن هو اللي بيتأكد منه عن طريق `IAttachmentDirectory`.

### 14.1 Changes

| # | Table | Change | Why |
|---|---|---|---|
| R3-1 | `platform.attachments` | **New table** (section 4): file metadata + soft delete. Platform goes from 2 to 3 tables; total 42 → 43 | One reusable file catalogue. Platform is the shared module every other module already reads through `Platform.Contracts` |
| R3-2 | `support.ticket_attachments` | Becomes a link table: `id`, `file_name`, `file_extension`, `content_type`, `size_bytes`, `sha256`, `storage_key` **removed**; `attachment_id` **added**; PK is now `(ticket_id, attachment_id)` | The metadata lives once, in `platform.attachments` |
| R3-3 | `support.ticket_attachments` | The extension and size CHECKs and UQ `(ticket_id, sha256)` move to the application (section 9) | Those columns are no longer in this table; the limits are Support's own rules (G11, `support.attachment_max_*` settings) |
| R3-4 | Cross-module references (2.1) | Added `attachments.uploaded_by_user_id` and `attachments.deleted_by_user_id` → users; `ticket_attachments.attachment_id` → platform.attachments | Cross-module rule 1: logical references only |
| R3-5 | `Platform.Contracts` | New `IAttachmentDirectory` | Replaces the missing FK: Support checks that the attachment exists and is not deleted before it links it (cross-module rule 3) |

Renamed while moving: `storage_key` → `attachments.storage_path`; `file_name` → `attachments.original_file_name`; the upload time `created_at` → `attachments.uploaded_at` (the link table keeps its own `created_at`). `size_bytes` widens from `int` to `bigint` and `file_extension` from `varchar(5)` to `varchar(10)` so other modules can use larger files and other types.
Not affected: `support.support_tickets` (columns unchanged), `platform.system_settings` (same keys; `support.attachment_max_count` / `_max_mb` are now the only place the limits live), `users.avatars.image_key` (a static app asset, not an uploaded file).

### 14.2 Reuse by other modules

A module that needs files adds its own link table in its own schema with the same shape: `<owner>_id` (FK to the owner, CASCADE) + `attachment_id` (logical → `platform.attachments`, UQ) + any module-specific columns (position, caption). It validates `attachment_id` through `IAttachmentDirectory`.

The polymorphic alternative (one table with `entity_type` + `entity_id`) was rejected: `entity_id` can have no FK, so CASCADE and per-module limits cannot be enforced, orphans are likely, and `entity_type` would tie the shared table to every module's names.

### 14.3 Assumptions and open points

| # | Item |
|---|---|
| A9 | **Orphan files.** A file can be uploaded and never linked (the user leaves the form), or its link can be removed. Platform cannot see link tables in other schemas. Proposed: the owning module soft-deletes the attachment through `Platform.Contracts` when it removes a link, and a clean-up job removes never-linked uploads older than a configurable age. The exact rule is decided when the Worker jobs are built. |
| A10 | Guest uploads have `uploaded_by_user_id = NULL`. Making sure a guest links only files they uploaded is an application concern (for example a short-lived upload token); nothing is stored for it in this design. |
| A11 | **Corrected 2026-12-03.** Platform's `InitialPlatform` migration exists and is not edited. `platform.attachments` is added by a separate migration, `20261203092711_AddAttachments` (specs/001-attachments). It is generated, but it is not applied automatically. Constraint and index names are lower case (`ck_`, `ux_`, `ix_`), as in Development-Guidelines §6.2. The Support link table (`support.ticket_attachments`) is not changed by that feature; ticket linking will be specified separately. |
