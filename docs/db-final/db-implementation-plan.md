# ilmi database implementation plan

**Status:** in progress. Option A (section 3.1) chosen. Users & Identity uses the **hybrid ASP.NET Core Identity** design (revision 2, decisions D1-D12 confirmed 2026-11-26).

> **Warning (2026-11-26):** the Phase 0 and Phase 1 code described below is **no longer in the working tree**. The files disappeared, only `bin/obj` output of `Ilmi.BuildingBlocks.Persistence` remains, and the Platform projects are back to empty `.gitkeep` folders. Both phases must be redone (or the files restored) before Phase 2. The rows below describe what was built and tested, not what is on disk today.

| Phase | Status | Result |
|---|---|---|
| 0 Shared setup | Done 2026-11-26, **files lost; redo** | `Ilmi.BuildingBlocks.Persistence` (`ModuleDbContext`, snake_case + `datetime2(3)` + RESTRICT conventions, `AuditInterceptor`, `AddModuleDbContext<T>`); `IAuditable`/`ICreatedBy`/`IUpdatedBy`, `IClock`, `ICurrentUser` in SharedKernel; `Microsoft.EntityFrameworkCore.Design` on Api; local tool manifest `dotnet-tools.json` (dotnet-ef 10.0.15); LocalDB connection string in `appsettings.Development.json`; LocalDB test fixture (`ILMI_TEST_SQLSERVER` overrides the server); 7 new architecture tests |
| 1 Platform | Done 2026-11-26, **files lost; redo** | Migration `InitialPlatform` (2 tables, 63 countries, 17 settings; `terms.current_version` = placeholder `TBD`); `ISystemSettings`, `ICountryDirectory`, `SettingKeys` in Platform.Contracts; 17 Platform tests (16 against a throw-away database, 1 domain rule) + 7 snake_case unit tests |
| 2 Users & Identity | Next (after 0 and 1 are restored) | Hybrid Identity, 20 tables; replaces the repo's unapplied `InitialUsersIdentity` |
| 3-6 | Not started | |

Generating a migration (the Api host reads the Development connection string):

```text
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet tool restore
dotnet tool run dotnet-ef migrations add <Name> --context <Module>DbContext --project src/Modules/<Module>/Ilmi.Modules.<Module>.Infrastructure --startup-project src/Host/Ilmi.Api --output-dir Persistence/Migrations
```

Sections below are the original plan.
**Implements:** [db-final-design.md](db-final-design.md) (approved 2026-11-26). Diagrams: [db-diagrams.md](db-diagrams.md).
**Stack:** .NET 10, EF Core 10 (`Microsoft.EntityFrameworkCore.SqlServer` 10.0.15, already referenced by every Infrastructure project), SQL Server 2019+ / Azure SQL.

The work is split into **one phase of shared setup (Phase 0)** and **one phase per module (Phases 1-6)**. Each module phase ends with exactly one initial migration for that module's schema and is reviewable on its own.

---

## 1. Confirmed decisions this plan relies on

| Item | Decision |
|---|---|
| Layout | 6 modules = 6 schemas = 6 DbContexts = 6 migration histories, 43 tables (revision 3 added `platform.attachments`) |
| Cross-module links | Logical Id columns only. No FK crosses a schema; existence is checked through the owning module's Contracts |
| Mobile | `mobile_e164` unique across **all** accounts (C5) |
| Accessibility display modes | Not stored |
| Parent | Stored Rule (`user_rule_assignments`) + `user_rule_history` |
| Events | Tentative tables inside Cms |
| Dependents | Created after the Parent enters the OTP, then `PendingActivation` (10 min) |
| ASP.NET Core Identity | **Hybrid** (revision 2): `IdentityDbContext<ApplicationUser, ApplicationRole, Guid, ...>` with a custom user-login type; Identity tables in `users`, snake_case, RESTRICT; Identity for user, password, lockout, social logins, future roles; custom tables for the rest. `MyAppDb` and its `Init` migration are not reused |
| Login audit | `ip_address` nullable; no user agent |
| Sessions | `expires_at` NOT NULL, sliding, configurable (default one year) |
| Internal users | No profile table, no security roles, no Rule for now (the `RegistrationOfficer` Rule exists with `rules.user_type = 'Internal'` but is not assigned yet) |
| Template texts | In application resources, not the database |

---

## 2. Inputs still needed (do not block Phase 0)

Source document: *ilmi_Web & Application_Phase 1-SRS_V3.1* (`docs/database/`). Values taken from it are in [db-seed-data.md](db-seed-data.md).

| # | Input | Needed by | Status |
|---|---|---|---|
| I1 | DDL03: the 63 countries | Phase 1 seed | **Resolved from SRS** (Saudi Arabia is the default) |
| I2a | DDL02 disability types (4) | Phase 2 seed | **Resolved from SRS** |
| I2b | Avatar list | Phase 2 seed | **Open**: not in the SRS; the table ships empty until supplied |
| I2c | Rule names ar | Phase 2 seed | Proposed in db-seed-data.md 2.2; confirm |
| I3 | Message templates MSG001-MSG005 and categories | Phase 3 seed | **Resolved from SRS** |
| I4 | DDL01 ticket types (5) | Phase 6 seed | **Resolved from SRS** |
| I5a | `otp.max_resends` | Phase 1 seed | Proposed 3 (SRS gives 3 for Forgot Password only); confirm |
| I5b | `terms.current_version` | Phase 1 seed | **Open**: not in the SRS; seeded as a placeholder flagged in the PR |
| I6 | SQL Server instance per environment and connection-string ownership | Phase 0 | Open; default: local SQL Server Developer edition in a container |

---

## 3. Phase 0: shared persistence setup (once, before any module)

**Goal:** every module DbContext is created the same way, with one place for conventions, so the six migrations look alike.

| Step | Work | Where | Notes |
|---|---|---|---|
| 0.1 | Decide where the shared EF conventions live | see 3.1 | **Recommendation:** new building block `Ilmi.BuildingBlocks.Persistence` |
| 0.2 | Conventions: snake_case names, `datetime2(3)` for `DateTime`/`DateTimeOffset`, strings as enums (`HasConversion<string>()` + max length), default `DeleteBehavior.Restrict`, no cascade unless configured | shared `ModelBuilder`/`ModelConfigurationBuilder` helpers | Snake case via `EFCore.NamingConventions` (`UseSnakeCaseNamingConvention()`), or a small custom convention if that package has no EF 10 build |
| 0.3 | Audit interceptor: sets `created_at` on Added and `updated_at` on Added/Modified for entities implementing `IAuditable`; sets `*_by_user_id` from an `ICurrentUser` port (null for Worker/system) | shared, registered per context | Pure interfaces (`IAuditable`, `ICurrentUser`, `IClock`) go in `Ilmi.SharedKernel` (no EF dependency) |
| 0.4 | Base registration helper `AddModuleDbContext<TContext>(schema)` that sets `UseSqlServer(conn, o => o.MigrationsHistoryTable("__EFMigrationsHistory", schema))`, the interceptor and retry-on-failure | shared | Every context calls `modelBuilder.HasDefaultSchema(schema)` |
| 0.5 | Connection string `ConnectionStrings:Ilmi` (one database) in Api and Worker `appsettings.Development.json` / user secrets; never committed with real credentials | hosts | |
| 0.6 | Design-time support: add `Microsoft.EntityFrameworkCore.Design` to `Ilmi.Api` (startup project); install `dotnet-ef` as a local tool (`.config/dotnet-tools.json`) | Api, repo root | One `IDesignTimeDbContextFactory` per context is optional; the Api host is enough once contexts are registered |
| 0.7 | Module registration entry point per module: `services.Add<Module>Infrastructure(configuration)` called from `Program.cs` of Api and Worker | each Infrastructure project | Keeps hosts thin |
| 0.8 | Test infrastructure: an integration-test fixture that creates a throw-away SQL Server database (Testcontainers `MsSql` or LocalDB) and applies all six contexts' migrations | `tests/Ilmi.IntegrationTests` | Needed from Phase 1 onwards |
| 0.9 | Architecture tests: extend for the new building block (if 0.1 is accepted) and add "no DbContext type from another module is referenced" | `tests/Ilmi.ArchitectureTests` | |

### 3.1 Where shared persistence code lives (choose one)

The current architecture test allows an Infrastructure project to reference **only** its own Application/Domain/Contracts and `Ilmi.SharedKernel`, and `Ilmi.SharedKernel` must reference nothing.

| Option | Change | Pros | Cons |
|---|---|---|---|
| **A (recommended)** New `src/BuildingBlocks/Ilmi.BuildingBlocks.Persistence` (EF Core, conventions, interceptor, registration helper), referenced by each module's Infrastructure | Update `Infrastructure_ReferencesOnlyOwnApplication` to allow it; add a test that it references only SharedKernel | One copy of conventions; six identical-looking migrations | One more project and one test change |
| B Copy the helpers into each module's `Infrastructure/Persistence` | None | No architecture change | Six copies drift over time |

---

## 4. Module phases

Each phase follows the same checklist (section 5) and ends with one migration named `Initial<Module>`.

### Phase 1: Platform (`platform`, 3 tables)

| Layer | Work |
|---|---|
| Domain | `SystemSetting`, `CountryCallingCode`, `Attachment` (revision 3; soft delete) |
| Infrastructure | `PlatformDbContext`; configurations for all three tables (PK `setting_key`, CHECK `value_type`, filtered UQ `is_default`, UQ `name_en`, CHECK `min_length <= max_length`; for `attachments`: UQ `storage_path`, `ck_attachments_size_bytes`, `ck_attachments_soft_delete`, IX `(uploaded_by_user_id, uploaded_at DESC)`, filtered IX on `sha256` and on `deleted_at`) |
| Seed | All `system_settings` keys from design section 4 (input I5); 63 countries (input I1) via `HasData`. `attachments` has no seed |
| Contracts | `ISystemSettings` (typed getters), `ICountryDirectory` (by id; validate national number length), **`IAttachmentDirectory`** (revision 3, see below) |
| Migration | `InitialPlatform` |
| Proves | The shared Phase 0 setup end to end: schema, history table, conventions, seeding |

**`IAttachmentDirectory` (needed because there is no FK).** `support.ticket_attachments.attachment_id` points at `platform.attachments` across schemas, so the database cannot check it. Support (and any later module with a link table) must call this interface in `Platform.Contracts` before inserting a link row. Minimum surface, to be refined when the code is written: `GetAsync(attachmentId)` → metadata (`file_extension`, `content_type`, `size_bytes`, `sha256`, `uploaded_by_user_id`) or null when missing or soft-deleted; `MarkDeletedAsync(attachmentId, deletedByUserId)` for when the owning module drops a link. Uploading the file and creating the row can live in the same contract or a sibling one (`IAttachmentStore`); that choice is left to implementation.

> **بالمصري:** مفيش FK بين `ticket_attachments` و`attachments` لإنهم في schemas مختلفة، فالداتابيز مش هتمنع إننا نربط تذكرة بفايل مش موجود. عشان كده لازم يبقى فيه interface في `Platform.Contracts` اسمه `IAttachmentDirectory`، وSupport يسأله قبل ما يربط: "الفايل ده موجود ومش ممسوح؟ وإيه نوعه وحجمه؟". ولو موديول شال الربط، يقدر يطلب من Platform يعمل soft delete للفايل.

### Phase 2: Users & Identity (`users`, 20 tables, hybrid Identity)

Starting point: the repo already has a Users & Identity implementation and an **unapplied** migration `20261125231946_InitialUsersIdentity` that predates the final design. It is deleted and regenerated (D10). Its differences from the design are listed in [db-identity-reuse-analysis.md](db-identity-reuse-analysis.md) section 7.3 and must all be fixed in this phase.

Split into four reviewable steps; one migration at the end (or several if preferred; see 6.3).

| Step | Tables | Points that need care in EF |
|---|---|---|
| 2.0 Identity mapping | `users`, `user_logins`, `roles`, `user_roles`, `role_claims`, `user_claims`, `user_tokens` | `UsersIdentityDbContext` derives from the full generic `IdentityDbContext<ApplicationUser, ApplicationRole, Guid, IdentityUserClaim<Guid>, IdentityUserRole<Guid>, ApplicationUserLogin, IdentityRoleClaim<Guid>, IdentityUserToken<Guid>>` (custom login type for the extra columns). It cannot derive from `ModuleDbContext`, so it applies the same shared conventions itself (schema, snake_case, `datetime2(3)`, RESTRICT) **after** `base.OnModelCreating`, plus explicit `ToTable(...)` names and `HasDatabaseName` for Identity's index names. `Email` NOT NULL; UQ `normalized_email`; UQ `user_logins(user_id)`; CHECK `login_provider IN ('Google','Apple')`. Identity options: `RequireUniqueEmail`, `UserName` = email, lockout options from `platform.system_settings` read at startup. Business columns of revision 1's `users` go on `ApplicationUser` (or a table-split Domain `User`, as the repo does today). |
| 2a Accounts | `external_user_profiles`, `avatars`, `disability_types`, `user_accessibility_needs`, `user_settings` | `users.user_type` CHECK `External, Internal`; plain FK profile `user_id` → `users.id` (no alternate key, no composite FK, no profile `user_kind` since the 2026-11-28 amendment); profile creation checks `user_type = 'External'` in the application. Profile `life_stage` CHECK `Child, Teen, Adult`. `notify_ilmi_special_needs` on `user_settings` (default 0), not on the profile. Persisted computed `teen_from_date`/`adult_from_date` (`HasComputedColumnSql(..., stored: true)`). `qr_code` with `UseCollation("Latin1_General_100_BIN2")` and `IsFixedLength()`. Name CHECK with Arabic ranges (N'' literal). Self FKs `created_by_user_id`/`updated_by_user_id` and `terms_accepted_by_user_id` as Restrict. `user_accessibility_needs` → profile CASCADE. `rowversion` via `IsRowVersion()`. |
| 2b Rules | `rules`, `user_rule_assignments`, `user_rule_history` | `rules.user_type` CHECK `External, Internal`; `age_from`/`age_to` `tinyint` NULL with `HasCheckConstraint("CK_rules_age_range", ...)` (both set iff `is_age_based = 1`, and `age_from <= age_to`); assigning a Rule checks Rule `user_type` = user `user_type` in the application. PK `user_id` on assignments; two FKs from history to `rules`; `related_family_link_id` is a plain column (no FK, no navigation) |
| 2c Authentication | `otp_challenges`, `verification_lockouts`, `user_sessions`, `quick_login_registrations`, `login_audit` | `binary(32)` columns (`HasMaxLength(32)` + `IsFixedLength()` on `byte[]`); `varbinary(max)` payload; filtered indexes (`HasFilter`); multi-column CHECK on Quick Login; `bigint IDENTITY` for `login_audit` |

| Also in Phase 2 | |
|---|---|
| Seed | `rules` (5, with `user_type`, `age_from`, `age_to`; see [db-seed-data.md](db-seed-data.md) 2.2), `avatars` (5), `disability_types` (4) (input I2) |
| Contracts | `IUserDirectory` (exists, kind, status), used by Family, Notifications, Support, Cms |
| Ports (Application) | An account port implemented in Infrastructure with `UserManager<ApplicationUser>` (create, set/check password, lockout, add social login, security stamp); `IOtpCodeHasher` (HMAC key from configuration/Key Vault), `IPayloadProtector` (encryption of `pending_payload`). `ApplicationUser`, `UserManager` and `SignInManager` never leave Infrastructure |
| Transactions | Flows that call `UserManager` and also write another module (create dependent + Rule + family link) run inside one explicit transaction on the shared connection; integration test proves a failure rolls back the `users` row |
| Migration | `InitialUsersIdentity` (regenerated) |
| Checks after migration | Only `users.*` objects created, all snake_case, no `AspNet*` names; creating a profile for an Internal user through the application is rejected (application rule; the database alone no longer blocks it); a `rules` row breaking `CK_rules_age_range` fails (age-based with a NULL age, or action-based with an age, or `age_from > age_to`); `rules.user_type` outside `External, Internal` fails; duplicate `normalized_email` fails; second `user_logins` row for one user fails; duplicate `mobile_e164` fails; 2012-02-29 gives `teen_from_date` 2025-03-01; second enabled Quick Login row for one device fails; deleting a user with a login is rejected (RESTRICT); a user with NULL `password_hash` can be created (social-only) |

### Phase 3: Notifications (`notifications`, 4 tables)

| Layer | Work |
|---|---|
| Domain | `NotificationTemplate`, `Notification`, `NotificationDelivery`, `PushDeviceToken` |
| Infrastructure | `NotificationsDbContext`; `notification_id` FK **SET NULL**; filtered indexes on `deleted_at`/`is_read`; ISJSON CHECK; `user_id` columns as plain indexed Guids |
| Seed | Templates with category (input I3) |
| Contracts | `INotificationSender` (enqueue delivery, optional in-app item) used by Users & Identity and Family |
| Migration | `InitialNotifications` (`push_device_tokens` included but unused until a provider exists, Q13) |

### Phase 4: Family (`family`, 1 table)

| Layer | Work |
|---|---|
| Domain | `FamilyLink` (status, method, unlink reason) |
| Infrastructure | `FamilyDbContext`; filtered UQ `(guardian_user_id, dependent_user_id) WHERE status = 'Active'`; CHECKs (`guardian <> dependent`, status ↔ `unlinked_at`) |
| Contracts | `IFamilyLinks` (has active link, list dependents) used by Users & Identity for guardian edit rights |
| Cross-module write | "Add/link dependent + guardian becomes Parent" and "last unlink → Adult" span Family and Users & Identity: **one transaction on a shared `DbConnection`** (`Database.UseTransaction`) is the documented approach; design the unit-of-work helper in this phase |
| Migration | `InitialFamily` |

### Phase 5: Cms (`cms`, 11 tables)

| Layer | Work |
|---|---|
| Domain | Cache entities + translations, `Event`/`EventTranslation` (tentative), `OnboardingCompletion` |
| Infrastructure | `CmsDbContext`; composite PKs `(parent_id, locale)` with CASCADE; self-reference on `exhibition_nodes` (Restrict); UQ `source_id` per root; UQ `(source_system, source_id)` on events; ISJSON CHECKs |
| Migration | `InitialCms` |
| Not in scope | The sync job itself (Worker) and the CMS client: blocked by Q26 and Q2 |

### Phase 6: Support (`support`, 4 tables + 1 sequence)

| Layer | Work |
|---|---|
| Domain | `TicketType`, `TicketStatus`, `SupportTicket`, `TicketAttachment` |
| Infrastructure | `SupportDbContext`; `HasSequence<int>("ticket_number_seq").StartsAt(10000).HasMin(10000).HasMax(99999).IsCyclic(false)`; `ticket_number` default `NEXT VALUE FOR support.ticket_number_seq` + CHECK; `ticket_attachments` as a link table (revision 3): PK `(ticket_id, attachment_id)`, UQ `attachment_id`, UQ `(ticket_id, attachment_no)`, CHECK `attachment_no` 1-5, CASCADE from `support_tickets`; `attachment_id` is a plain indexed property with **no FK or navigation** to Platform |
| Application | Before linking a file: `IAttachmentDirectory.GetAsync` (exists, not deleted), extension in G11 list, size `<= support.attachment_max_mb`, count `<= support.attachment_max_count`, no duplicate `sha256` on the same ticket. These replace the CHECKs/UQ that the old table had |
| Depends on | Phase 1 `IAttachmentDirectory` |
| Seed | `ticket_types` (input I4), `ticket_statuses` (`Submitted`) |
| Migration | `InitialSupport` |

---

## 5. Per-module checklist (definition of done)

1. Entities in `Domain/Entities` (no EF attributes; private setters; factory methods for invariants).
2. One `IEntityTypeConfiguration<T>` per table in `Infrastructure/Persistence/Configurations`, applied with `ApplyConfigurationsFromAssembly`.
3. Every PK, FK, UQ, filtered index, CHECK, default, collation and delete rule in the design table is present: compare the generated migration line by line with the design.
4. No navigation property or FK to another module's entity; cross-module columns are plain properties with an index.
5. Migration generated with `--context <Module>DbContext --output-dir Persistence/Migrations`; its `Up` creates only objects in the module's schema; `Down` drops them cleanly.
6. Idempotent script reviewed: `dotnet ef migrations script --idempotent --context <Module>DbContext`.
7. Integration test: apply migration to an empty database, insert a valid row per table, and assert that each CHECK/UQ rejects a bad row.
8. Architecture tests green; `dotnet build` with no warnings in the new code.
9. Design docs updated if anything changed during implementation (no silent drift).

---

## 6. Migrations: running and deploying

### 6.1 Commands (template)

```text
dotnet tool restore
dotnet ef migrations add Initial<Module> --context <Module>DbContext \
  --project src/Modules/<Module>/Ilmi.Modules.<Module>.Infrastructure \
  --startup-project src/Host/Ilmi.Api --output-dir Persistence/Migrations
dotnet ef migrations script --idempotent --context <Module>DbContext \
  --project ... --startup-project src/Host/Ilmi.Api -o artifacts/sql/<module>.sql
```

### 6.2 Deployment

- **Production:** idempotent SQL scripts (or `dotnet ef migrations bundle` per context) run by the pipeline in build order: Platform, Users & Identity, Notifications, Family, Cms, Support. The order is not required for correctness (no cross-schema FKs), but keeps seed-dependent checks meaningful.
- **Never** `Database.Migrate()` at Api start-up in production (several instances would race). Allowed in Development and integration tests only.
- Database user for the app: DML only; migrations run with a separate DDL-capable identity.

### 6.3 Migration granularity

One initial migration per module (6 total). Later changes create new migrations in the owning module only. Phase 2 may be split into three migrations (2a/2b/2c) if reviewers prefer smaller diffs; the end schema is identical.

**Revision 2 amendment (2026-11-28).** `users.user_kind` → `user_type`, profile `user_type` → `life_stage`, profile `user_kind` removed, `notify_ilmi_special_needs` moved to `user_settings`, and `rules.user_type` / `age_from` / `age_to` added. Because `InitialUsersIdentity` is regenerated (D10), these go straight into it. **No separate migration is written** and no existing database is upgraded: a database built from the pre-amendment schema is dropped and re-created ([db-final-design.md](db-final-design.md) section 13.2).

---

## 7. Risks and how the plan handles them

| Risk | Handling |
|---|---|
| Name CHECK with Arabic ranges behaves differently under the chosen collation | Integration test with Arabic, English, digits, tatweel and diacritics in Phase 2 |
| Computed persisted column rejected (non-deterministic expression) | Expression uses only `DATEADD` on a `date` column (deterministic); verified by the Phase 2 migration test |
| `EFCore.NamingConventions` not yet available for EF 10 | Fallback: a 20-line custom convention in the shared building block |
| Cross-module transaction (Family + Users & Identity) leaks one context into another | Only a shared connection/transaction is passed; architecture test forbids referencing another module's DbContext |
| Lookup data missing (inputs I1-I5) | Seeds isolated in their own `HasData` blocks; a follow-up migration adds rows without touching structure |
| Tentative tables (events, push tokens) change later | Kept in their own configuration files; changed by a normal follow-up migration |

---

## 8. Out of scope for this plan

Application use cases, controllers, the Worker jobs (age transition, CMS/events sync, delivery sender, integrity checks), internal security roles and permissions, account deletion and retention (Q16), and ticket lifecycle (Q15).

## 9. Proposed sequence

| Order | Deliverable | Depends on |
|---|---|---|
| 1 | Phase 0 shared setup + decision 3.1 | I6 |
| 2 | Phase 1 Platform → `InitialPlatform` | Phase 0, I1, I5 |
| 3 | Phase 2 Users & Identity → `InitialUsersIdentity` | Phase 1, I2 |
| 4 | Phase 3 Notifications → `InitialNotifications` | Phase 0, I3 |
| 5 | Phase 4 Family → `InitialFamily` | Phase 2 |
| 6 | Phase 5 Cms → `InitialCms` | Phase 0 |
| 7 | Phase 6 Support → `InitialSupport` | Phase 0, I4, Phase 1 (`IAttachmentDirectory`) |

Phase 5 depends only on Phase 0, and Phase 6 on Phase 0 plus Phase 1's `IAttachmentDirectory` (revision 3), so they can run in parallel with Phases 2-4 if more than one developer is available.

---

## Change log

| Date | Revision | What changed in this plan | Why |
|---|---|---|---|
| 2026-12-01 | 3 | Phase 1: Platform has 3 tables (`attachments` added) and a new contract `IAttachmentDirectory`. Phase 6: `ticket_attachments` is a link table; the extension, size and duplicate-hash rules move to the application; Phase 6 now depends on Phase 1. | General, reusable attachments ([db-final-design.md](db-final-design.md) section 14). The contract is needed because `attachment_id` crosses schemas and has no FK. |

> **بالمصري:** الخطة اتعدّلت في حتتين: Phase 1 (Platform) بقى فيها جدول `attachments` وinterface اسمه `IAttachmentDirectory`، وPhase 6 (Support) بقى فيها `ticket_attachments` جدول ربط وبيستخدم الـ interface ده عشان يتأكد من الفايل قبل ما يربطه. ومفيش migration اتكتب، ده تعديل في الخطة بس.
