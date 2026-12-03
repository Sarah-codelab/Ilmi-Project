# Ilmi Database Documentation

This document describes every module, table and attribute (column) of the Ilmi database.

- **Approved design (source of truth for intent):** the database table and column reference `db-table-reference-updated.md` (committed in the repository as `docs/database/db-table-reference.md`; design revision 3 of the table reference, Users & Identity amended on 2026-11-28).
- **Current implementation:** the EF Core entities, configurations and migrations under `src/Modules/*/Ilmi.Modules.*.Infrastructure`. Every table, column, key, index and constraint of the implementation was read back from a database created by applying all migrations (SQL Server LocalDB) and compared with this document.
- **How design and implementation are shown:** the attribute tables and the `Constraints` / `Indexes` / `Relationships` text are the approved design. Where the implementation states more (for example a delete behavior, a default, an index) or differs, it is marked `implementation` in the cell and listed in the `Implementation (current database ...)` block at the end of each table and in [Differences between the approved design and the current implementation](#differences-design-vs-implementation).
- **Nothing was invented.** Where neither the design nor the implementation states a value, the document says `Not Specified`.
- **Scope:** documentation only. No schema, migration, entity or code was changed to produce or update this file.
- Table and attribute names are preserved exactly as written in the source. Code names for the concepts of section 2: `UserType` (`users.user_type`), `LifeStage` (`external_user_profiles.life_stage`) and Rule (`rules` / `user_rule_assignments`).

## Summary

| Module | Schema | Tables | Attributes (column rows) |
|---|---|---|---|
| Platform | `platform` | 3 | 31 |
| Users & Identity | `users` | 21 | 169 |
| Notifications | `notifications` | 4 | 37 |
| Family | `family` | 1 | 14 |
| Cms | `cms` | 11 | 88 |
| Support | `support` | 4 | 37 |
| **Total** | | **44** | **376** |

`users.user_credentials` (source section 2.11) was removed in revision 2 and is not counted.

## Table of Contents

- [Differences between the approved design and the current implementation](#differences-design-vs-implementation)
- [Conventions used by the source](#conventions)
- [Entity Relationship overview](#entity-relationship-overview)
- [1. Module Platform](#module-platform)
  - [1.1 `platform.system_settings`](#t-platform_system_settings)
  - [1.2 `platform.country_calling_codes`](#t-platform_country_calling_codes)
  - [1.3 `platform.attachments`](#t-platform_attachments)
- [2. Module Users & Identity](#module-users)
  - [2.1 `users.users`](#t-users_users)
  - [2.2 `users.external_user_profiles`](#t-users_external_user_profiles)
  - [2.3 `users.internal_users`](#t-users_internal_users)
  - [2.4 `users.avatars`](#t-users_avatars)
  - [2.5 `users.disability_types`](#t-users_disability_types)
  - [2.6 `users.user_accessibility_needs`](#t-users_user_accessibility_needs)
  - [2.7 `users.user_settings`](#t-users_user_settings)
  - [2.8 `users.rules`](#t-users_rules)
  - [2.9 `users.user_rule_assignments`](#t-users_user_rule_assignments)
  - [2.10 `users.user_rule_history`](#t-users_user_rule_history)
  - [2.12 `users.user_logins`](#t-users_user_logins)
  - [2.13 `users.otp_challenges`](#t-users_otp_challenges)
  - [2.14 `users.verification_lockouts`](#t-users_verification_lockouts)
  - [2.15 `users.user_sessions`](#t-users_user_sessions)
  - [2.16 `users.quick_login_registrations`](#t-users_quick_login_registrations)
  - [2.17 `users.login_audit`](#t-users_login_audit)
  - [2.18.1 `users.roles`](#t-users_roles)
  - [2.18.2 `users.user_roles`](#t-users_user_roles)
  - [2.18.3 `users.role_claims`](#t-users_role_claims)
  - [2.18.4 `users.user_claims`](#t-users_user_claims)
  - [2.18.5 `users.user_tokens`](#t-users_user_tokens)
  - [2.11 `users.user_credentials` (removed)](#t-users_user_credentials-removed)
- [3. Module Notifications](#module-notifications)
  - [3.1 `notifications.notification_templates`](#t-notifications_notification_templates)
  - [3.2 `notifications.notifications`](#t-notifications_notifications)
  - [3.3 `notifications.notification_deliveries`](#t-notifications_notification_deliveries)
  - [3.4 `notifications.push_device_tokens`](#t-notifications_push_device_tokens)
- [4. Module Family](#module-family)
  - [4.1 `family.family_links`](#t-family_family_links)
- [5. Module Cms](#module-cms)
  - [5.1 `cms.content_pages`](#t-cms_content_pages)
  - [5.2 `cms.exhibition_nodes`](#t-cms_exhibition_nodes)
  - [5.3 `cms.exhibition_node_translations`](#t-cms_exhibition_node_translations)
  - [5.4 `cms.exhibitions`](#t-cms_exhibitions)
  - [5.5 `cms.exhibition_translations`](#t-cms_exhibition_translations)
  - [5.6 `cms.update_categories`](#t-cms_update_categories)
  - [5.7 `cms.updates`](#t-cms_updates)
  - [5.8 `cms.update_translations`](#t-cms_update_translations)
  - [5.9 `cms.events`](#t-cms_events)
  - [5.10 `cms.event_translations`](#t-cms_event_translations)
  - [5.11 `cms.onboarding_completions`](#t-cms_onboarding_completions)
- [6. Module Support](#module-support)
  - [6.1 `support.ticket_types`](#t-support_ticket_types)
  - [6.2 `support.ticket_statuses`](#t-support_ticket_statuses)
  - [6.3 `support.support_tickets`](#t-support_support_tickets)
  - [6.4 `support.ticket_attachments`](#t-support_ticket_attachments)
- [Cross-module references](#cross-module-references)

---

<a id="differences-design-vs-implementation"></a>
## Differences between the approved design and the current implementation

Result of comparing all 43 tables (363 columns) with the live schema produced by the migrations. **Names, data types and nullability of all 363 columns match the design** (the earlier differences D2, D5 and D11 were resolved by migration `AlignDefaultsAndIdentityKeyLengths`). All primary keys, foreign keys (targets), unique indexes, filtered indexes, CHECK constraints and the sequence match. The differences are:

| # | Area | Approved design | Current implementation |
|---|---|---|---|
| D1 | Foreign key delete behavior | `RESTRICT`, or not stated for many foreign keys | SQL Server has no `RESTRICT`; EF Core `Restrict` is created as **`NO ACTION`** (same effect: the delete is refused). `CASCADE` (translations, attachments, accessibility needs) and `SET NULL` (`notification_deliveries.notification_id`) are as designed. Foreign keys with no stated behavior are `NO ACTION`. |
| D2 | Identity key column length (**resolved**) | `nvarchar(128)` for `users.user_logins.login_provider`, `.provider_key` and `users.user_tokens.login_provider`, `.name` | **Resolved by migration `AlignDefaultsAndIdentityKeyLengths`:** these four columns are now `nvarchar(128)`, as designed. (Before it they were `nvarchar(450)`, the ASP.NET Core Identity default key length.) No type difference remains. |
| D3 | Extra indexes (foreign-key support) | Not listed | 13 additional indexes: `IX_exhibitions_node_id`, `ix_notifications_template_code`, `ix_notification_deliveries_template_code`, `IX_user_rule_history_changed_by_user_id`, `IX_user_rule_history_from_rule_id`, `IX_user_rule_history_to_rule_id`, `IX_users_created_by_user_id`, `IX_users_updated_by_user_id`, `ix_support_tickets_ticket_type_id`, `ix_support_tickets_status_code`, `ix_user_rule_assignments_assigned_by`, `ix_external_user_profiles_terms_accepted_by`, `ix_otp_challenges_initiated_by_user_id`. |
| D4 | Defaults and identity not stated in the design | `verification_lockouts.updated_at` has no default; `cms.update_categories.id` is only `smallint` PK | `verification_lockouts.updated_at` defaults to `SYSUTCDATETIME()`; `cms.update_categories.id` is an `IDENTITY` column. All other defaults named in the design (`created_at`, `updated_at`, `attempt_count`, `is_read`, `account_status`, `is_active`, the opt-ins, `ticket_number`, `status_code`) match. |
| D5 | Stray database defaults (**resolved**) | None | **Resolved by migration `AlignDefaultsAndIdentityKeyLengths`:** the 16 placeholder defaults (empty string, 0, empty GUID, `0001-01-01`) that `AlignWithDbReferenceRev3` created on NOT NULL columns of `users.users`, `external_user_profiles`, `rules`, `verification_lockouts`, `login_audit` and `user_sessions` are dropped. The users schema now has 17 default constraints, all stated in the design or the EF model. |
| D6 | Seed data | Countries (63, DDL03), ticket types (5, DDL01), notification templates (MSG001–MSG005), about 20 system settings, 4 disability types, 5 Rules (Arabic names confirmed), `Submitted` status | Seeded: `platform.country_calling_codes` 245 rows (migration `SeedCountryCallingCodes`, all countries and territories, not the 63 of DDL03: see its Implementation block); `platform.system_settings` 9 rows; `users.disability_types` 4 rows; `users.rules` 5 rows (`name_ar` NULL); `support.ticket_statuses` 1 row (`Submitted`). **Empty:** `support.ticket_types`, `notifications.notification_templates`, `users.avatars`, `cms.update_categories`. The seeded rows are listed in each table's Implementation block. |
| D7 | Self-references of `users.users` | `created_by_user_id` and `updated_by_user_id` are foreign keys (self) | Implemented as designed. An earlier version of this document wrongly showed them as plain columns; corrected. |
| D8 | Object names | Not specified | Module-owned indexes are `ux_*` (unique) and `ix_*`; CHECKs are `ck_*` (`CK_rules_age_range` as in the design); foreign keys are `FK_<table>_<referenced table>_<column>`; primary keys are `PK_<table>`. Identity-created indexes keep Identity-style names (`RoleNameIndex`, `IX_user_roles_role_id`, `IX_user_claims_user_id`, `IX_role_claims_role_id`). |
| D9 | Collation | `qr_code` uses `Latin1_General_100_BIN2` | As designed. `locale` (Cms) and `language` (`user_settings`) use the database default collation (`SQL_Latin1_General_CP1_CI_AS` on the test server). |
| D10 | Behavior behind audit columns (not a schema difference) | `created_by_user_id` / `updated_by_user_id` are set by the audit interceptor from the signed-in user | Only the Users & Identity module has a current-user port. In the other modules the interceptors set the timestamps only; `*_by` columns (`platform.system_settings.updated_by_user_id`, `family.family_links.created_by_user_id` / `updated_by_user_id`, etc.) stay NULL until a current-user port is added. `users.login_audit.ip_address` is never filled (policy Q16 open). |
| D11 | Default `0` on counters (**resolved**) | `users.otp_challenges.attempt_count` and `resend_count` default to `0` | **Resolved by migration `AlignDefaultsAndIdentityKeyLengths`:** both columns now have the database default `0` (`CONVERT([tinyint],(0))`), as designed. |

Not part of the comparison: the documented Mermaid diagram and relationship list now include the two `users.users` self-references (D7) and the delete-behavior note (D1).

---

<a id="conventions"></a>
## Conventions used by the source

Copied from source section 0 so that terms such as PK, FK, logical reference, UQ and the shared audit columns are defined next to the tables.

#### 0.1 Words used in the tables

| Term | Meaning |
|---|---|
| **PK** | Primary key: the column (or columns) that identifies one row. |
| **FK** | Foreign key: a column that must match a row in another table. The database enforces it. FKs exist **only inside one module**. |
| **logical →** | A reference to a table in **another module**. It stores the other row's Id but has **no FK**. The application checks that the row exists, using the other module's `Contracts`. |
| **UQ** | Unique: no two rows may have the same value. A *filtered* UQ applies only to rows that match a condition (for example only active rows). |
| **CHECK** | A rule the database checks on every insert and update (for example "value must be `Web` or `Mobile`"). |
| **IX** | A normal index, used to make a query fast. |
| **default** | The value SQL Server uses when the insert does not provide one. |
| **computed PERSISTED** | SQL Server calculates the value from other columns and stores it, so it can be indexed. Nobody writes it. |
| **Null?** | `yes` = the column may be empty (NULL). `no` = always filled. |

#### 0.2 Columns that appear in many tables

These columns are explained once here. In each table below they are listed again with a short reminder.

| Column | Type | What it is for | Who sets it |
|---|---|---|---|
| `id` | `uniqueidentifier`, `bigint IDENTITY` or `smallint` | Row identifier. Business entities use a GUID that **the application** generates (sequential, so inserts stay fast). High-volume logs use an auto-increment `bigint`. Small lookup lists use a `smallint` plus a readable `code`. | The application (GUID), SQL Server (IDENTITY), or the seed (lookups) |
| `created_at` | `datetime2(3)` | When the row was inserted, in UTC. Default `SYSUTCDATETIME()`. | The EF Core audit interceptor (the default is a safety net) |
| `updated_at` | `datetime2(3)` | When the row last changed, in UTC. | The EF Core audit interceptor on every save |
| `created_by_user_id` / `updated_by_user_id` | `uniqueidentifier` | Which user created or last changed the row. **NULL means the system did it** (a background job, or self-registration before a user exists). | The audit interceptor, from the signed-in user |
| `row_version` | `rowversion` | Optimistic concurrency. SQL Server changes it on every update. If two people edit the same row, the second save fails instead of silently overwriting the first. | SQL Server (automatic) |
| `sort_order` | `smallint` | Order in which a lookup list is shown in dropdowns. | Seed data |
| `is_active` | `bit` | Hides a lookup value from new choices without deleting it (old rows may still point to it). | Seed data or an admin |
| `name_en` / `name_ar` | `nvarchar(100)` | Display name in English and Arabic. | Seed data |

#### 0.3 General rules that explain many design choices

* **Enum columns** are `varchar` with a CHECK listing the allowed values. The values are written exactly like the C# enum members (PascalCase, for example `PendingActivation`). EF Core stores the enum as text.
* **All times are UTC** `datetime2(3)` (millisecond precision). Dates of birth are `date` (no time).
* **Secrets are never stored in clear text**: passwords are hashed, OTP codes and refresh tokens are stored as SHA-256/HMAC (`binary(32)`), and temporary form data is encrypted (`varbinary(max)`).
* **Nothing is hard-deleted** for users in Phase 1. Rows are deactivated, revoked or soft-deleted instead.
* **`nvarchar`** is used for anything a person types or anything in Arabic. **`varchar`** is used for codes, hashes and ASCII-only values.

**How the attribute tables below map to the source:** `Primary Key` is *Yes* / *Yes (part n)* for (parts of) the primary key; `Foreign Key` shows the target and delete behavior, or `Logical →` for a reference to another module that has no database foreign key; `Nullable` is the source `Null?` value; `Default Value` is only what the source states. Constraints and indexes are listed under each table.

---

<a id="entity-relationship-overview"></a>
## Entity Relationship overview

Built only from the foreign keys (`FK →`) and logical references (`logical →`) stated in the source. Solid lines are database foreign keys inside a module. Dotted lines are logical cross-module references (no foreign key; the application checks them through the owning module's Contracts). Entity names are written `schema_table` because Mermaid does not allow dots.

```mermaid
erDiagram
    users_users ||..o{ platform_system_settings : "updated_by_user_id (logical)"
    users_users ||..o{ platform_attachments : "uploaded_by_user_id / deleted_by_user_id (logical)"
    users_users ||--o{ users_users : "created_by_user_id / updated_by_user_id (self)"
    users_users ||--o| users_external_user_profiles : "user_id"
    platform_country_calling_codes ||..o{ users_external_user_profiles : "mobile_country_id (logical)"
    users_avatars ||--o{ users_external_user_profiles : "avatar_id"
    users_users ||--o{ users_external_user_profiles : "terms_accepted_by_user_id"
    users_users ||--o| users_internal_users : "user_id"
    users_avatars ||--o{ users_internal_users : "avatar_id"
    users_users ||--o{ users_internal_users : "updated_by_user_id"
    users_external_user_profiles ||--o{ users_user_accessibility_needs : "user_id"
    users_disability_types ||--o{ users_user_accessibility_needs : "disability_type_id"
    users_users ||--o| users_user_settings : "user_id"
    users_users ||--o| users_user_rule_assignments : "user_id"
    users_rules ||--o{ users_user_rule_assignments : "rule_id"
    users_users ||--o{ users_user_rule_assignments : "assigned_by_user_id"
    users_users ||--o{ users_user_rule_history : "user_id"
    users_rules ||--o{ users_user_rule_history : "from_rule_id"
    users_rules ||--o{ users_user_rule_history : "to_rule_id"
    family_family_links ||..o{ users_user_rule_history : "related_family_link_id (logical)"
    users_users ||--o{ users_user_rule_history : "changed_by_user_id"
    users_users ||--o{ users_user_logins : "user_id"
    users_users ||--o{ users_otp_challenges : "user_id"
    users_users ||--o{ users_otp_challenges : "initiated_by_user_id"
    users_users ||--o{ users_user_sessions : "user_id"
    users_users ||--o{ users_quick_login_registrations : "user_id"
    users_users ||--o{ users_login_audit : "user_id"
    users_users ||--o{ users_user_roles : "user_id"
    users_roles ||--o{ users_user_roles : "role_id"
    users_roles ||--o{ users_role_claims : "role_id"
    users_users ||--o{ users_user_claims : "user_id"
    users_users ||--o{ users_user_tokens : "user_id"
    users_users ||..o{ notifications_notifications : "user_id (logical)"
    notifications_notification_templates ||--o{ notifications_notifications : "template_code"
    notifications_notifications ||--o{ notifications_notification_deliveries : "notification_id"
    users_users ||..o{ notifications_notification_deliveries : "user_id (logical)"
    notifications_notification_templates ||--o{ notifications_notification_deliveries : "template_code"
    users_users ||..o{ notifications_push_device_tokens : "user_id (logical)"
    users_users ||..o{ family_family_links : "guardian_user_id (logical)"
    users_users ||..o{ family_family_links : "dependent_user_id (logical)"
    users_users ||..o{ family_family_links : "unlinked_by_user_id (logical)"
    users_users ||..o{ family_family_links : "created_by_user_id (logical)"
    users_users ||..o{ family_family_links : "updated_by_user_id (logical)"
    cms_exhibition_nodes ||--o{ cms_exhibition_nodes : "parent_id"
    cms_exhibition_nodes ||--o{ cms_exhibition_node_translations : "node_id"
    cms_exhibition_nodes ||--o{ cms_exhibitions : "node_id"
    cms_exhibitions ||--o{ cms_exhibition_translations : "exhibition_id"
    cms_update_categories ||--o{ cms_updates : "category_id"
    cms_updates ||--o{ cms_update_translations : "update_id"
    cms_events ||--o{ cms_event_translations : "event_id"
    users_users ||..o{ cms_onboarding_completions : "user_id (logical)"
    support_ticket_types ||--o{ support_support_tickets : "ticket_type_id"
    support_ticket_statuses ||--o{ support_support_tickets : "status_code"
    users_users ||..o{ support_support_tickets : "user_id (logical)"
    platform_country_calling_codes ||..o{ support_support_tickets : "mobile_country_id (logical)"
    support_support_tickets ||--o{ support_ticket_attachments : "ticket_id"
```

### Relationship list

| From (table.column) | Type | To (table.column) | Delete behavior |
|---|---|---|---|
| `platform.system_settings.updated_by_user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `platform.attachments.uploaded_by_user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `platform.attachments.deleted_by_user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `users.users.created_by_user_id` | Foreign key (self) | `users.users.id` | RESTRICT (SQL Server: NO ACTION) |
| `users.users.updated_by_user_id` | Foreign key (self) | `users.users.id` | RESTRICT (SQL Server: NO ACTION) |
| `users.external_user_profiles.user_id` | Foreign key | `users.users.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.external_user_profiles.mobile_country_id` | Logical reference (no FK) | `platform.country_calling_codes.id` | n/a |
| `users.external_user_profiles.avatar_id` | Foreign key | `users.avatars.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.external_user_profiles.terms_accepted_by_user_id` | Foreign key | `users.users.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.internal_users.user_id` | Foreign key | `users.users.id` | RESTRICT (SQL Server: NO ACTION) |
| `users.internal_users.avatar_id` | Foreign key | `users.avatars.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.internal_users.updated_by_user_id` | Foreign key | `users.users.id` | RESTRICT (SQL Server: NO ACTION) |
| `users.user_accessibility_needs.user_id` | Foreign key | `users.external_user_profiles.user_id` | CASCADE |
| `users.user_accessibility_needs.disability_type_id` | Foreign key | `users.disability_types.id` | RESTRICT (SQL Server: NO ACTION) |
| `users.user_settings.user_id` | Foreign key | `users.users.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.user_rule_assignments.user_id` | Foreign key | `users.users.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.user_rule_assignments.rule_id` | Foreign key | `users.rules.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.user_rule_assignments.assigned_by_user_id` | Foreign key | `users.users.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.user_rule_history.user_id` | Foreign key | `users.users.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.user_rule_history.from_rule_id` | Foreign key | `users.rules.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.user_rule_history.to_rule_id` | Foreign key | `users.rules.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.user_rule_history.related_family_link_id` | Logical reference (no FK) | `family.family_links.id` | n/a |
| `users.user_rule_history.changed_by_user_id` | Foreign key | `users.users.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.user_logins.user_id` | Foreign key | `users.users.id` | RESTRICT (SQL Server: NO ACTION) |
| `users.otp_challenges.user_id` | Foreign key | `users.users.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.otp_challenges.initiated_by_user_id` | Foreign key | `users.users.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.user_sessions.user_id` | Foreign key | `users.users.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.quick_login_registrations.user_id` | Foreign key | `users.users.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.login_audit.user_id` | Foreign key | `users.users.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `users.user_roles.user_id` | Foreign key | `users.users.id` | RESTRICT (SQL Server: NO ACTION) |
| `users.user_roles.role_id` | Foreign key | `users.roles.id` | RESTRICT (SQL Server: NO ACTION) |
| `users.role_claims.role_id` | Foreign key | `users.roles.id` | RESTRICT (SQL Server: NO ACTION) |
| `users.user_claims.user_id` | Foreign key | `users.users.id` | RESTRICT (SQL Server: NO ACTION) |
| `users.user_tokens.user_id` | Foreign key | `users.users.id` | RESTRICT (SQL Server: NO ACTION) |
| `notifications.notifications.user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `notifications.notifications.template_code` | Foreign key | `notifications.notification_templates.code` | delete behavior Not Specified in design; implementation: NO ACTION |
| `notifications.notification_deliveries.notification_id` | Foreign key | `notifications.notifications.id` | SET NULL |
| `notifications.notification_deliveries.user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `notifications.notification_deliveries.template_code` | Foreign key | `notifications.notification_templates.code` | delete behavior Not Specified in design; implementation: NO ACTION |
| `notifications.push_device_tokens.user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `family.family_links.guardian_user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `family.family_links.dependent_user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `family.family_links.unlinked_by_user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `family.family_links.created_by_user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `family.family_links.updated_by_user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `cms.exhibition_nodes.parent_id` | Foreign key | `cms.exhibition_nodes.id` | RESTRICT (SQL Server: NO ACTION) |
| `cms.exhibition_node_translations.node_id` | Foreign key | `cms.exhibition_nodes.id` | CASCADE |
| `cms.exhibitions.node_id` | Foreign key | `cms.exhibition_nodes.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `cms.exhibition_translations.exhibition_id` | Foreign key | `cms.exhibitions.id` | CASCADE |
| `cms.updates.category_id` | Foreign key | `cms.update_categories.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `cms.update_translations.update_id` | Foreign key | `cms.updates.id` | CASCADE |
| `cms.event_translations.event_id` | Foreign key | `cms.events.id` | CASCADE |
| `cms.onboarding_completions.user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `support.support_tickets.ticket_type_id` | Foreign key | `support.ticket_types.id` | delete behavior Not Specified in design; implementation: NO ACTION |
| `support.support_tickets.status_code` | Foreign key | `support.ticket_statuses.code` | delete behavior Not Specified in design; implementation: NO ACTION |
| `support.support_tickets.user_id` | Logical reference (no FK) | `users.users.id` | n/a |
| `support.support_tickets.mobile_country_id` | Logical reference (no FK) | `platform.country_calling_codes.id` | n/a |
| `support.ticket_attachments.ticket_id` | Foreign key | `support.support_tickets.id` | CASCADE |

---

<a id="module-platform"></a>
## 1. Module Platform

**Schema:** `platform` · **Tables:** 3 (source states 2; `attachments` added by design revision 3, specs/001-attachments)

**Module description (from source):**

Shared configuration and reference data. Platform depends on no other module, which is why it is built first.

<a id="t-platform_system_settings"></a>
### 1.1 `platform.system_settings`

**Table kind:** Configuration

**Purpose / description (from source):**

**Purpose:** a key/value store for numbers and switches that the business may change without a new release: OTP expiry, lock times, session lifetime, job intervals, attachment limits. Every module reads it through `Platform.Contracts` (`ISystemSettings`). It is needed by registration, login, OTP, Add Dependent, Contact Us and the background jobs.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `setting_key` | `varchar(100)` | Yes | No | No | Not Specified | The setting's name, for example `otp.expiry_seconds`. Dotted names group related settings. It is not called `key` because `KEY` is a reserved word in SQL Server. Code uses constants (`SettingKeys`) instead of typing the string. |
| `setting_value` | `nvarchar(500)` | No | No | No | Not Specified | The value, always stored as text (for example `"180"`, `"true"`). The reader converts it using `value_type`. |
| `value_type` | `varchar(10)` | No | No | No | Not Specified | Tells the reader how to parse the value. `Duration` is a whole number of seconds or minutes, as the key name says. A wrong value (for example `"abc"` for an `Int`) is rejected by the domain before saving. |
| `description` | `nvarchar(500)` | No | No | Yes | Not Specified | Human explanation for admins ("How long an OTP code is valid"). Optional. |
| `created_at` | `datetime2(3)` | No | No | No | `SYSUTCDATETIME()` | Audit, see 0.2. |
| `updated_at` | `datetime2(3)` | No | No | No | `SYSUTCDATETIME()` | Audit, see 0.2. Shows when a value last changed. |
| `updated_by_user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | Yes | Not Specified | Which admin changed the value. NULL when the value came from the seed. There is no `created_by_user_id` because settings are created by the seed only. |
| `row_version` | `rowversion` | No | No | No | Not Specified | Concurrency, see 0.2. Two admins cannot overwrite each other's change. |

**Constraints:**

- `value_type`: CHECK Int, Duration, Bool, String

**Indexes:**

only the PK. The table is tiny (about 20 rows) and is read by key.

**Relationships:**

none inside the module. One logical reference to Users & Identity (`updated_by_user_id`).

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_system_settings` (setting_key)
- **Foreign keys:** none (references to other modules are logical)
- **CHECK constraints:** `ck_system_settings_value_type`
- **Column defaults:** `created_at` = `SYSUTCDATETIME()`; `updated_at` = `SYSUTCDATETIME()`
- **Seed data present (9 row(s)):** setting_key="account.pending_activation_minutes", setting_value="10", value_type="Duration"; setting_key="add_dependent.lock_minutes", setting_value="10", value_type="Duration"; setting_key="login.lock_minutes", setting_value="10", value_type="Duration"; setting_key="login.max_failures", setting_value="5", value_type="Int"; setting_key="otp.expiry_seconds", setting_value="180", value_type="Duration"; setting_key="otp.lock_minutes", setting_value="10", value_type="Duration"; setting_key="otp.max_resends", setting_value="3", value_type="Int"; setting_key="session.mobile_timeout_seconds", setting_value="31536000", value_type="Duration"; setting_key="session.web_timeout_seconds", setting_value="31536000", value_type="Duration"
- **Difference from the design:** the design says about 20 rows; 9 keys are seeded (OTP, login lock, session timeouts, Add Dependent lock, pending activation). `account.pending_activation_minutes` is a name chosen by the implementation. The job-interval and attachment-limit keys are not seeded.

<a id="t-platform_country_calling_codes"></a>
### 1.2 `platform.country_calling_codes`

**Table kind:** Lookup

**Purpose / description (from source):**

**Purpose:** the countries and territories offered for a mobile number (the design names the 63 of SRS list DDL03; the seeded list is wider, see Implementation), with their international calling code and the allowed length of a national mobile number. It feeds the country dropdown on registration and Contact Us, and validates mobile numbers (GSR017).

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `smallint` | Yes | No | No | Not Specified | Fixed number assigned in the seed (Saudi Arabia = 1). Other modules store this id, so **it must never change** after seeding. |
| `name_en` | `nvarchar(100)` | No | No | No | Not Specified | Country name in English, for the dropdown. Unique so the list has no duplicates. |
| `name_ar` | `nvarchar(100)` | No | No | No | Not Specified | Country name in Arabic. |
| `calling_code` | `varchar(5)` | No | No | No | Not Specified | For example `+966`. **Not unique**: the USA and Canada both use `+1`. |
| `min_length` | `tinyint` | No | No | No | Not Specified | Shortest allowed national number (without the calling code). |
| `max_length` | `tinyint` | No | No | No | Not Specified | Longest allowed national number. Together these two validate what the user types. |
| `example` | `varchar(20)` | No | No | Yes | Not Specified | A sample number to show as a placeholder in the form. Optional. |
| `is_default` | `bit` | No | No | No | Not Specified | Marks the country pre-selected in the dropdown (Saudi Arabia). The filtered unique index allows **only one** default row. |
| `sort_order` | `smallint` | No | No | No | Not Specified | Display order in the dropdown. |
| `is_active` | `bit` | No | No | No | Not Specified | Hides a country from new forms without breaking existing rows that use it. |

**Constraints:**

- `name_en`: UQ
- `min_length`: CHECK min_length <= max_length
- `is_default`: filtered UQ WHERE is_default = 1

**Indexes:**

UQ `name_en`; filtered UQ on `is_default` (only one default).

**Relationships:**

none inside the module. Referenced **logically** by `users.external_user_profiles.mobile_country_id` and `support.support_tickets.mobile_country_id`.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_country_calling_codes` (id)
- **Foreign keys:** none (references to other modules are logical)
- **Unique indexes:** `ux_country_calling_codes_default` (is_default) WHERE ([is_default]=(1)); `ux_country_calling_codes_name_en` (name_en)
- **CHECK constraints:** `ck_country_calling_codes_length`
- **Seed data present:** 245 rows, added by migration `SeedCountryCallingCodes` (`CountryCallingCodeSeed.cs`, `HasData`): every ISO 3166 country and territory with its own assigned calling code, 206 distinct codes (shared codes kept: `+1` 25 regions, `+44` 4, `+590` 3, `+61` 3, and 8 codes shared by two). Saudi Arabia is id 1 and the only default row; the rest are alphabetical by English name from id 2, `sort_order` = id, all active. Sources: Google libphonenumber metadata (Python port `phonenumbers` 9.0.44) for calling codes, national **mobile** number length range and example (digits without the code); Unicode CLDR 49 (Babel 2.19.0) for the English and Arabic names. Excluded: non-geographic codes (+800, +808, +870, +878, +881, +882, +883, +888, +979) and Antarctica. Ids are stored by other modules and must never change; new countries take the next free id.
- **Difference from the design:** the design says the table holds the 63 countries of SRS list DDL03. That list is not in the repository, so the implementation seeds all 245 regions instead and uses its own ids (only Saudi Arabia = 1 matches). **Open:** which of them the dropdown should offer (deactivate the others with `is_active = 0` in a later migration) and whether the SRS row numbers must be kept as ids; both need the SRS list.

<a id="t-platform_attachments"></a>
### 1.3 `platform.attachments`

**Table kind:** Transactional

**Purpose / description (from source):**

**Purpose:** one row per uploaded file, shared by every module (design revision 3, [db-final-design.md](db-final/db-final-design.md) section 4; feature [specs/001-attachments](../specs/001-attachments/spec.md)). The bytes are in file storage; the row holds the metadata. A module links an attachment from its own link table (no foreign key across modules) and checks it through `Platform.Contracts.IAttachmentDirectory`. API: `api/attachments` (upload, details, download, soft delete).

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Sequential GUID set by the domain. |
| `original_file_name` | `nvarchar(255)` | No | No | No | Not Specified | The name as uploaded, without any directory part. Display and download only; never used in a path. |
| `stored_file_name` | `nvarchar(255)` | No | No | No | Not Specified | `{id:N}.{extension}`, generated by the server. |
| `file_extension` | `varchar(10)` | No | No | No | Not Specified | Lower case, no dot. Allowed today: jpg, jpeg, png, pdf, pptx, doc, docx (`AttachmentOptions`). |
| `content_type` | `varchar(150)` | No | No | No | Not Specified | MIME type from the server's extension map, never from the client. Returned as the download's `Content-Type`. |
| `size_bytes` | `bigint` | No | No | No | Not Specified | Real size counted on upload. Limit 3 MB (3,145,728) in `AttachmentOptions`. |
| `storage_path` | `nvarchar(500)` | No | No | No | Not Specified | RELATIVE storage key `attachments/{yyyy}/{MM}/{stored_file_name}`, never an absolute path; the storage adapter resolves it against its own root. Unique. |
| `sha256` | `binary(32)` | No | No | Yes | Not Specified | SHA-256 of the content, computed by the server. Always set by uploads. |
| `uploaded_by_user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | Yes | Not Specified | The uploader. Nullable on purpose (guest uploads may come later); uploads need a session today. |
| `uploaded_at` | `datetime2(3)` | No | No | No | `SYSUTCDATETIME()` | Upload time, UTC. |
| `is_deleted` | `bit` | No | No | No | `0` | Soft delete. Deleted rows are never returned. |
| `deleted_at` | `datetime2(3)` | No | No | Yes | Not Specified | Set together with `is_deleted = 1`. |
| `deleted_by_user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | Yes | Not Specified | Who deleted it; NULL when the system did. |

**Constraints:**

- `size_bytes`: CHECK size_bytes > 0
- soft delete: CHECK (is_deleted = 0 AND deleted_at IS NULL AND deleted_by_user_id IS NULL) OR (is_deleted = 1 AND deleted_at IS NOT NULL)
- `storage_path`: UQ

**Indexes:**

UQ `storage_path`; `(uploaded_by_user_id, uploaded_at DESC)`; filtered `sha256` WHERE NOT NULL; filtered `deleted_at` WHERE is_deleted = 1 (for the clean-up job, F002).

**Relationships:**

none inside the module. Two logical references to Users & Identity. Will be linked logically by `support.ticket_attachments.attachment_id` when ticket linking is specified (not part of 001-attachments; Support is unchanged).

**Implementation (from the migration `20261203092711_AddAttachments`, not applied to a database yet):**

- **Primary key:** `PK_attachments` (id)
- **Foreign keys:** none (references to other modules are logical)
- **Unique indexes:** `ux_attachments_storage_path` (storage_path)
- **Indexes:** `ix_attachments_uploaded_by_uploaded_at` (uploaded_by_user_id, uploaded_at DESC); `ix_attachments_sha256` (sha256) WHERE ([sha256] IS NOT NULL); `ix_attachments_deleted_at` (deleted_at) WHERE ([is_deleted] = 1)
- **CHECK constraints:** `ck_attachments_size_bytes`; `ck_attachments_soft_delete`
- **Column defaults:** `uploaded_at` = `SYSUTCDATETIME()`; `is_deleted` = `0`
- **Seed data present:** none
- **Storage:** Development stores files in a local folder (`Attachments:LocalStorage:RootPath`, outside the web and content roots); every other environment answers 503 `integration.not_configured` until a production adapter exists (F001).

---

<a id="module-users"></a>
## 2. Module Users & Identity

**Schema:** `users` · **Tables:** 21 (source states 21)

**Module description (from source):**

7 tables come from **ASP.NET Core Identity** (renamed to snake_case, Guid keys, in schema `users`): `users`, `user_logins`, `roles`, `user_roles`, `role_claims`, `user_claims`, `user_tokens`. The other 14 are custom. Identity's code (`UserManager`) reads and writes the Identity tables; our code adds the business columns.

Everything about a person and how they sign in: accounts, profiles, Rules, special needs, preferences, password, Google/Apple login, OTP, lockouts, sessions, Quick Login and the login log (UC002-UC008).

Three ideas must never be mixed:

| Concept | Values | Where it lives |
|---|---|---|
| **UserType** | `External` (public app users), `Internal` (staff) | `users.user_type`; also `rules.user_type` (whom a Rule is for) |
| **LifeStage** (age group) | `Child` 6-12, `Teen` 13-16, `Adult` 17+ | `external_user_profiles.life_stage` |
| **Rule** (business role) | `Child`, `Teen`, `Adult`, `Parent`, `RegistrationOfficer` | `user_rule_assignments` → `rules` |

Until the 2026-11-28 amendment these were called UserKind (`user_kind`) and UserType (`user_type`, the age group). Older notes may still use those names.

<a id="t-users_users"></a>
### 2.1 `users.users`

**Table kind:** Entity (ASP.NET Core Identity user table with business columns)

**Purpose / description (from source):**

**Purpose:** one row per account, for both External and Internal users. It is **ASP.NET Core Identity's user table** (`AspNetUsers`, mapped by `ApplicationUser : IdentityUser<Guid>`), renamed to snake_case, with our business columns added. It holds what every account has: email (the login identifier), password, lockout, name, status. Every other module points here by `users.id`. Used by all registration and login use cases.

Columns marked *(Identity)* are defined and maintained by ASP.NET Core Identity; the others are ours.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | *(Identity)* The user's id, generated by the application. This is the id other modules store as `user_id`. |
| `user_name` | `nvarchar(256)` | No | No | No | Not Specified | *(Identity)* Identity requires a user name. We always set it **equal to the email**, because users log in by email only. |
| `normalized_user_name` | `nvarchar(256)` | No | No | No | Not Specified | *(Identity)* Upper-case copy of `user_name`, used by Identity for lookups. |
| `email` | `nvarchar(256)` | No | No | No | Not Specified | *(Identity)* The **only** login identifier (C6). Configured NOT NULL. |
| `normalized_email` | `nvarchar(256)` | No | No | No | Not Specified | *(Identity)* Upper-case copy of the email. The unique index here makes `A@x.com` and `a@x.com` the same account. |
| `email_confirmed` | `bit` | No | No | No | Not Specified | *(Identity)* Yes/no: the user proved they own the email. Updated after successful email OTP verification. |
| `password_hash` | `nvarchar(max)` | No | No | Yes | Not Specified | *(Identity)* The password after Identity's slow, salted hash (PBKDF2). **NULL means the account has no password** and signs in only with Google/Apple (C4). |
| `password_changed_at` | `datetime2(3)` | No | No | Yes | Not Specified | When the password was last set. NULL for social-only accounts. |
| `security_stamp` | `nvarchar(max)` | No | No | Yes | Not Specified | *(Identity)* A random value Identity changes when security data changes (for example a new password). Sessions created before the change can be rejected. |
| `concurrency_stamp` | `nvarchar(max)` | No | No | Yes | Not Specified | *(Identity)* Identity's own concurrency check (a random value changed on each update). |
| `phone_number` | `nvarchar(max)` | No | No | Yes | Not Specified | *(Identity)* **Not used.** The mobile number lives in `external_user_profiles` (it needs a country and global uniqueness). Always NULL. |
| `phone_number_confirmed` | `bit` | No | No | No | Not Specified | *(Identity)* Not used; always 0. |
| `two_factor_enabled` | `bit` | No | No | No | Not Specified | *(Identity)* Not used (our email OTP is a separate mechanism); always 0. |
| `lockout_end` | `datetimeoffset` | No | No | Yes | Not Specified | *(Identity)* The account cannot log in with a password before this time (`login.lock_minutes`, 10). NULL = not locked. `datetimeoffset` is Identity's type, an accepted exception to the `datetime2(3)` rule. |
| `lockout_enabled` | `bit` | No | No | No | Not Specified | *(Identity)* Whether lockout applies to this account. Always 1. |
| `access_failed_count` | `int` | No | No | No | Not Specified | *(Identity)* Wrong passwords in a row. Reset after a successful login. At `login.max_failures` (5), `lockout_end` is set. Only passwords; wrong OTP codes are counted in `verification_lockouts`. |
| `user_type` | `varchar(8)` | No | No | No | Not Specified | Says whether this is a public user or staff. Only `External` users may have an `external_user_profiles` row; the application checks this (see 2.2). Renamed from `user_kind` on 2026-11-28. |
| `first_name` | `nvarchar(250)` | No | No | No | Not Specified | First name (G13). The CHECK blocks digits and symbols. |
| `last_name` | `nvarchar(250)` | No | No | No | Not Specified | Last name. |
| `account_status` | `varchar(17)` | No | No | No | `Active` | Life-cycle state. `PendingActivation` is used for a dependent account created by a Parent: it must be activated within 10 minutes. `Deactivated` blocks the account permanently. |
| `is_active` | `bit` | No | No | No | `1` | Administrative on/off switch, separate from the life cycle (for example staff can block access temporarily). Sign-in is allowed only when `is_active = 1` **and** `account_status = 'Active'`. |
| `activation_expires_at` | `datetime2(3)` | No | No | Yes | Not Specified | Deadline to activate a pending account. NULL for every other status. A background job deactivates or removes expired pending accounts. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Audit (0.2). Registration time. |
| `updated_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Audit (0.2). |
| `created_by_user_id` | `uniqueidentifier` | No | FK → users.users.id (self), RESTRICT (SQL Server: NO ACTION) | Yes | Not Specified | Who created the account. NULL for self-registration. Filled with the Parent's id when a Parent creates a dependent, or the staff member's id for internal accounts. |
| `updated_by_user_id` | `uniqueidentifier` | No | FK → users.users.id (self), RESTRICT (SQL Server: NO ACTION) | Yes | Not Specified | Who last changed the row (the user, their guardian, or staff). |
| `row_version` | `rowversion` | No | No | No | Not Specified | Concurrency (0.2). For example a guardian and the user editing at the same time. Kept next to Identity's `concurrency_stamp` for consistency with the other tables. |

**Constraints:**

- `normalized_user_name`: UQ
- `normalized_email`: UQ
- `user_type`: CHECK External, Internal
- `first_name`: CHECK Arabic/English letters and spaces only
- `last_name`: same CHECK
- `account_status`: CHECK Active, PendingActivation, Deactivated; default Active
- `activation_expires_at`: CHECK: required when account_status = 'PendingActivation'

**Indexes:**

UQ `normalized_email`; UQ `normalized_user_name`; filtered IX `(activation_expires_at) WHERE account_status = 'PendingActivation'` so the expiry job finds pending accounts quickly.

**Relationships:**

self-references for the two audit columns. Parent table of every other table in this module.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_users` (id)
- **Foreign keys:** `FK_users_users_created_by_user_id` (created_by_user_id) → `users.users(id)` NO ACTION; `FK_users_users_updated_by_user_id` (updated_by_user_id) → `users.users(id)` NO ACTION
- **Unique indexes:** `ux_users_normalized_email` (normalized_email); `ux_users_normalized_user_name` (normalized_user_name)
- **Other indexes:** `ix_users_activation_expires_at` (activation_expires_at) WHERE ([account_status]='PendingActivation'); `IX_users_created_by_user_id` (created_by_user_id) — **not in the design (supports a foreign key)**; `IX_users_updated_by_user_id` (updated_by_user_id) — **not in the design (supports a foreign key)**
- **CHECK constraints:** `ck_users_account_status`; `ck_users_activation_expiry`; `ck_users_first_name`; `ck_users_last_name`; `ck_users_user_type`
- **Column defaults:** `account_status` = `'Active'`; `is_active` = `1`; `created_at` = `SYSUTCDATETIME()`; `updated_at` = `SYSUTCDATETIME()`
- **Difference from the design:** `created_by_user_id` / `updated_by_user_id` are real foreign keys to `users.users.id` (self-references).
- **Difference from the design:** the unique indexes are named `ux_users_normalized_email` and `ux_users_normalized_user_name`; Identity keeps its own `PK_users` name.

<a id="t-users_external_user_profiles"></a>
### 2.2 `users.external_user_profiles`

**Table kind:** Entity (1 to 0..1 profile of an External user)

**Purpose / description (from source):**

**Purpose:** extra details that **only External users** have: date of birth, age group, mobile, QR code, avatar, accepted terms. One row per External user (1 to 0..1). Needed by registration (UC002/UC003), profile (UC006/UC007), Family linking by QR code, and the daily age job.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `user_id` | `uniqueidentifier` | Yes | FK → users.id, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | Same id as the account. Using it as the PK makes the relationship 1 to 1. The account must have `users.user_type = 'External'`: the application checks this when it creates the profile, and the integrity job reports violations. (Until 2026-11-28 a `user_kind` column plus a composite FK enforced this in the database; that column was removed.) |
| `date_of_birth` | `date` | No | No | No | Not Specified | Used to compute the age group. The application rejects future dates (ERR017). |
| `gender` | `varchar(6)` | No | No | Yes | Not Specified | Optional. NULL when the user did not answer. |
| `life_stage` | `varchar(5)` | No | No | No | Not Specified | Current age group (renamed from `user_type` on 2026-11-28). Set at registration from the date of birth, then recalculated by the daily age job using the age ranges in `users.rules`. |
| `mobile_country_id` | `smallint` | No | Logical → platform.country_calling_codes.id (no FK; other module) | No | Not Specified | Which country the mobile number belongs to. No FK because Platform is another module. |
| `mobile_national_number` | `varchar(15)` | No | No | No | Not Specified | The number without the calling code, exactly as typed (digits only). Its length is checked against the country's `min_length`/`max_length` by the application. |
| `mobile_e164` | `varchar(16)` | No | No | No | Not Specified | The full international number, for example `+966501234567`. The application builds it from the two previous columns. It is **unique across all accounts**, children included (C5). Comparing this column avoids problems with `+1` being shared by two countries. |
| `qr_code` | `char(10), collation Latin1_General_100_BIN2` | No | No | No | Not Specified | A personal code shown as a QR code. A guardian scans it (or types it) to link a dependent. The binary collation makes the comparison exact and case-sensitive. |
| `avatar_id` | `smallint` | No | FK → avatars.id, delete behavior Not Specified in design; implementation: NO ACTION | Yes | Not Specified | The avatar picture the user chose. NULL = no avatar chosen. |
| `terms_version` | `varchar(20)` | No | No | No | Not Specified | Which version of the terms and conditions was accepted (G15). When the terms change, the app can ask users to accept again. |
| `terms_accepted_at` | `datetime2(3)` | No | No | No | Not Specified | When the terms were accepted. |
| `terms_accepted_by_user_id` | `uniqueidentifier` | No | FK → users.id, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | Who accepted: the user themself, or the Parent who created the dependent. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Audit (0.2). |
| `updated_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Audit (0.2). |
| `row_version` | `rowversion` | No | No | No | Not Specified | Concurrency (0.2). A guardian and a teen may edit the same profile. |

**Constraints:**

- `gender`: CHECK Male, Female
- `life_stage`: CHECK Child, Teen, Adult
- `mobile_national_number`: CHECK digits only
- `mobile_e164`: UQ
- `qr_code`: UQ; CHECK uppercase letters and digits only

**Indexes:**

UQ `mobile_e164` (one account per mobile); UQ `qr_code`; IX `(avatar_id)` (supports the FK). The daily age job evaluates `date_of_birth` against the age ranges in `users.rules`.

**Relationships:**

FK to `users` (`user_id`), FK to `avatars`, FK to `users` for `terms_accepted_by_user_id`. Logical reference to Platform countries. Parent of `user_accessibility_needs`.

**Notes (from source):**

"Has special needs" is **not a column**: it is true when the user has at least one row in `user_accessibility_needs`.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_external_user_profiles` (user_id)
- **Foreign keys:** `FK_external_user_profiles_avatars_avatar_id` (avatar_id) → `users.avatars(id)` NO ACTION; `FK_external_user_profiles_users_terms_accepted_by_user_id` (terms_accepted_by_user_id) → `users.users(id)` NO ACTION; `FK_external_user_profiles_users_user_id` (user_id) → `users.users(id)` NO ACTION
- **Unique indexes:** `ux_external_user_profiles_mobile_e164` (mobile_e164); `ux_external_user_profiles_qr_code` (qr_code)
- **Other indexes:** `ix_external_user_profiles_avatar_id` (avatar_id); `ix_external_user_profiles_terms_accepted_by` (terms_accepted_by_user_id) — **not in the design (supports a foreign key)**
- **CHECK constraints:** `ck_external_user_profiles_gender`; `ck_external_user_profiles_life_stage`; `ck_external_user_profiles_mobile_digits`; `ck_external_user_profiles_qr_code`
- **Column defaults:** `created_at` = `SYSUTCDATETIME()`; `updated_at` = `SYSUTCDATETIME()`

<a id="t-users_internal_users"></a>
### 2.3 `users.internal_users` (Internal Users)

**Table kind:** Entity (1 to 0..1 profile of an Internal user)

**Purpose / description (from source):**

**Purpose:** identifies the Internal (staff) accounts that have an internal-user record. The common account attributes (name, email, password, status and Identity/security fields) remain in `users.users`; this table is the one-to-one extension point for internal-user-specific data. Only accounts whose `users.user_type = 'Internal'` may have a row here. The application enforces this condition.

The table stores staff-specific profile details. Common account attributes (name, email, password, status and Identity/security fields) remain in `users.users`. Only accounts whose `users.user_type = 'Internal'` may have a row here; the application enforces this condition.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `user_id` | `uniqueidentifier` | Yes | FK → users.users.id, RESTRICT (SQL Server: NO ACTION) | No | Not Specified | Same id as the account. Enforces one Internal Users record per account and prevents an Internal Users record without a corresponding account. The application verifies that the referenced account has `user_type = 'Internal'`. |
| `mobile_phone` | `varchar(16)` | No | No | Yes | Not Specified | Internal user's mobile number in international E.164 format (for example `+201012345678`). Nullable when no mobile number is provided. |
| `avatar_id` | `smallint` | No | FK → avatars.id, delete behavior Not Specified in design; implementation: NO ACTION | Yes | Not Specified | The avatar picture selected by the internal user. NULL means no avatar was selected. |
| `date_of_birth` | `date` | No | No | Yes | Not Specified | Internal user's date of birth. Nullable when it is not collected. |
| `updated_at` | `datetime2(3)` | No | No | No | `SYSUTCDATETIME()` | When this internal-user profile was last changed, in UTC. Set by the EF Core audit interceptor (see 0.2). |
| `updated_by_user_id` | `uniqueidentifier` | No | FK → users.users.id, RESTRICT (SQL Server: NO ACTION) | Yes | Not Specified | The account that last changed this profile. NULL means the change was made by the system. |

**Constraints:**

- Not Specified (no CHECK or unique constraint is stated for this table beyond its keys)

**Indexes:**

PK on `user_id`; IX on `avatar_id` to support the avatar FK; IX on `updated_by_user_id` to support the audit-user FK.

**Relationships:**

one-to-one with `users.users` through `user_id`; references `users.avatars` through `avatar_id`; `updated_by_user_id` references `users.users.id`.

**Notes (from source):**

**Naming note:** the requested `update_at` and `update_by` are written as `updated_at` and `updated_by_user_id` to match the audit-column naming convention used throughout this document.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_internal_users` (user_id)
- **Foreign keys:** `FK_internal_users_avatars_avatar_id` (avatar_id) → `users.avatars(id)` NO ACTION; `FK_internal_users_users_updated_by_user_id` (updated_by_user_id) → `users.users(id)` NO ACTION; `FK_internal_users_users_user_id` (user_id) → `users.users(id)` NO ACTION
- **Other indexes:** `ix_internal_users_avatar_id` (avatar_id); `ix_internal_users_updated_by_user_id` (updated_by_user_id)
- **Column defaults:** `updated_at` = `SYSUTCDATETIME()`

<a id="t-users_avatars"></a>
### 2.4 `users.avatars`

**Table kind:** Lookup

**Purpose / description (from source):**

**Purpose:** the fixed list of avatar pictures a user can pick on registration or in the profile. The list is not in the SRS yet, so the table may ship empty.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `smallint` | Yes | No | No | Not Specified | Fixed id from the seed. Stored in `external_user_profiles.avatar_id`. |
| `code` | `varchar(40)` | No | No | No | Not Specified | Stable readable key (for example `FOX`), used by code and the apps instead of the number. |
| `name_en` | `nvarchar(100)` | No | No | No | Not Specified | English label (for accessibility, for example screen readers). |
| `name_ar` | `nvarchar(100)` | No | No | Yes | Not Specified | Arabic label. Nullable because the Arabic names were not provided (Q25). |
| `image_key` | `nvarchar(250)` | No | No | No | Not Specified | Name or path of the image file in the app's static assets. The database does not store the image itself. |
| `sort_order` | `smallint` | No | No | No | Not Specified | Display order (0.2). |
| `is_active` | `bit` | No | No | No | Not Specified | Hide an avatar from new choices without breaking users who already picked it (0.2). |

**Constraints:**

- `code`: UQ

**Indexes:**

UQ `code`.

**Relationships:**

referenced by `external_user_profiles.avatar_id`.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_avatars` (id)
- **Foreign keys:** none (references to other modules are logical)
- **Unique indexes:** `ux_avatars_code` (code)
- **Seed data present:** none (the table is created empty)
- **Difference from the design:** the design says the table may ship empty; it is created empty.

<a id="t-users_disability_types"></a>
### 2.5 `users.disability_types`

**Table kind:** Lookup

**Purpose / description (from source):**

**Purpose:** the 4 types of special needs from SRS list DDL02 (for example "Unable to walk"). Users pick from it in the "special needs" part of registration and profile.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `smallint` | Yes | No | No | Not Specified | Fixed id from the seed. |
| `code` | `varchar(40)` | No | No | No | Not Specified | Stable readable key, for example `UnableToWalk`. |
| `name_en` | `nvarchar(100)` | No | No | No | Not Specified | English label. |
| `name_ar` | `nvarchar(100)` | No | No | No | Not Specified | Arabic label (provided by the SRS). |
| `sort_order` | `smallint` | No | No | No | Not Specified | Display order. |
| `is_active` | `bit` | No | No | No | Not Specified | Hide a type without deleting it. |

**Constraints:**

- `code`: UQ

**Indexes:**

UQ `code`.

**Relationships:**

referenced by `user_accessibility_needs.disability_type_id`.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_disability_types` (id)
- **Foreign keys:** none (references to other modules are logical)
- **Unique indexes:** `ux_disability_types_code` (code)
- **Seed data present (4 row(s)):** id=1, code="UnableToWalk", name_en="Unable to Walk"; id=2, code="UnableToWalkLongDistances", name_en="Unable to Walk Long Distances"; id=3, code="VisualImpairmentBlindness", name_en="Visual Impairment / Blindness"; id=4, code="HearingLossDeafness", name_en="Hearing Loss / Deafness"

<a id="t-users_user_accessibility_needs"></a>
### 2.6 `users.user_accessibility_needs`

**Table kind:** Junction

**Purpose / description (from source):**

**Purpose:** which special needs a user declared. A user can have several, so this is a many-to-many link between profiles and disability types. Used by registration and profile, and by staff who prepare visit assistance.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `user_id` | `uniqueidentifier` | Yes (part 1) | FK → external_user_profiles.user_id, CASCADE | No | Not Specified | The user. CASCADE: these rows belong to the profile and have no meaning without it. |
| `disability_type_id` | `smallint` | Yes (part 2) | FK → disability_types.id, RESTRICT (SQL Server: NO ACTION) | No | Not Specified | The declared need. RESTRICT: a type in use cannot be deleted. The two-column PK stops the same need being added twice. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | When the need was declared. There is no `updated_at`: a row is either present or removed, never edited. |

**Constraints:**

- Not Specified (no CHECK or unique constraint is stated for this table beyond its keys)

**Indexes:**

IX `(disability_type_id)` for "all users with need X" and for the FK.

**Relationships:**

`user_id` → `users.external_user_profiles.user_id` (foreign key); `disability_type_id` → `users.disability_types.id` (foreign key)

**Notes (from source):**

This table is **not** about the app's accessibility display modes (high contrast, large text). Those are a frontend setting and are not stored.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_user_accessibility_needs` (user_id, disability_type_id)
- **Foreign keys:** `FK_user_accessibility_needs_disability_types_disability_type_id` (disability_type_id) → `users.disability_types(id)` NO ACTION; `FK_user_accessibility_needs_external_user_profiles_user_id` (user_id) → `users.external_user_profiles(user_id)` CASCADE
- **Other indexes:** `ix_user_accessibility_needs_disability_type_id` (disability_type_id)
- **Column defaults:** `created_at` = `SYSUTCDATETIME()`

<a id="t-users_user_settings"></a>
### 2.7 `users.user_settings`

**Table kind:** Entity (1 to 0..1 settings of a user)

**Purpose / description (from source):**

**Purpose:** personal preferences and consents for every user (External and Internal): app language and email opt-ins. Used by the Settings screen and by Notifications to decide whether a marketing email or newsletter may be sent. One row per user at most (1 to 0..1, keyed by `user_id`); a missing row means all defaults.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `user_id` | `uniqueidentifier` | Yes | FK → users.id, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | One settings row per user. |
| `language` | `char(2)` | No | No | No | Not Specified | Preferred language for the app and for emails. |
| `marketing_emails_opt_in` | `bit` | No | No | No | `0` | The user agreed to receive marketing emails (G14). Off by default. |
| `newsletter_opt_in` | `bit` | No | No | No | `0` | The user agreed to receive the newsletter (G14). Off by default. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Audit (0.2). |
| `updated_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Audit (0.2). |
| `row_version` | `rowversion` | No | No | No | Not Specified | Concurrency (0.2). |

**Constraints:**

- `language`: CHECK ar, en

**Indexes:**

only the PK.

**Relationships:**

`user_id` → `users.users.id` (foreign key)

**Notes (from source):**

Account and security emails (OTP, password) are always sent, whatever these flags say. The template's `category` in Notifications decides that.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_user_settings` (user_id)
- **Foreign keys:** `FK_user_settings_users_user_id` (user_id) → `users.users(id)` NO ACTION
- **CHECK constraints:** `ck_user_settings_language`
- **Column defaults:** `created_at` = `SYSUTCDATETIME()`; `updated_at` = `SYSUTCDATETIME()`; `marketing_emails_opt_in` = `0`; `newsletter_opt_in` = `0`

<a id="t-users_rules"></a>
### 2.8 `users.rules`

**Table kind:** Lookup

**Purpose / description (from source):**

**Purpose:** the list of business Rules: `Child`, `Teen`, `Adult`, `Parent`, `RegistrationOfficer`. A Rule decides what a user may do in the app (for example a Parent can manage dependents). These are **not** security roles.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `smallint` | Yes | No | No | Not Specified | Fixed id from the seed. |
| `code` | `varchar(30)` | No | No | No | Not Specified | Stable key used by code: `Child`, `Teen`, `Adult`, `Parent`, `RegistrationOfficer`. |
| `name_en` | `nvarchar(100)` | No | No | No | Not Specified | English display name. |
| `name_ar` | `nvarchar(100)` | No | No | Yes | Not Specified | Arabic display name (proposed names were confirmed; nullable in the design because they were missing at first). |
| `user_type` | `varchar(8)` | No | No | No | Not Specified | Which kind of user the Rule is for: `Internal` for RegistrationOfficer, `External` for the others. The application only assigns a Rule to a user with the same `users.user_type`. Added 2026-11-28. |
| `age_from` | `tinyint` | No | No | Yes | Not Specified | Youngest age (in whole years, inclusive) for an age-based Rule. NULL for action-assigned Rules such as Parent and RegistrationOfficer. Added 2026-11-28. |
| `age_to` | `tinyint` | No | No | Yes | Not Specified | Oldest age (inclusive). Same nullability rule as `age_from`, and `age_from <= age_to`. Adult uses `120` to mean "no upper limit". Added 2026-11-28. |
| `sort_order` | `smallint` | No | No | No | Not Specified | Display order. |
| `is_active` | `bit` | No | No | No | Not Specified | Disable a Rule without deleting it. |

**Constraints:**

- `code`: UQ
- `user_type`: CHECK External, Internal

**Indexes:**

UQ `code`.
These are business Rules, not ASP.NET Core Identity roles: they never go into `roles` / `user_roles` (2.18).

**Relationships:**

referenced by `user_rule_assignments.rule_id` and the two rule columns of `user_rule_history`.

**Notes (from source):**

**Constraint `CK_rules_age_range`:** `((age_from IS NOT NULL AND age_to IS NOT NULL AND age_from <= age_to) OR (age_from IS NULL AND age_to IS NULL))`. Age-based Rules have both age bounds; action-assigned Rules have neither.
The age ranges for Child, Teen and Adult must remain consistent with the life-stage boundaries (6–12, 13–16 and 17+).

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_rules` (id)
- **Foreign keys:** none (references to other modules are logical)
- **Unique indexes:** `ux_rules_code` (code)
- **CHECK constraints:** `CK_rules_age_range`; `ck_rules_user_type`
- **Seed data present (5 row(s)):** id=1, code="Child", age_from=6, age_to=12, user_type="External"; id=2, code="Teen", age_from=13, age_to=16, user_type="External"; id=3, code="Adult", age_from=17, age_to=120, user_type="External"; id=4, code="Parent", age_from=None, age_to=None, user_type="External"; id=5, code="RegistrationOfficer", age_from=None, age_to=None, user_type="Internal"
- **Difference from the design:** the design says Arabic names were confirmed; the seed leaves `name_ar` NULL.

<a id="t-users_user_rule_assignments"></a>
### 2.9 `users.user_rule_assignments`

**Table kind:** Entity (current Rule of a user)

**Purpose / description (from source):**

**Purpose:** the **current** Rule of each user (one per user). For example an Adult who adds a dependent gets the `Parent` Rule, and goes back to `Adult` when the last dependent is unlinked.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `user_id` | `uniqueidentifier` | Yes | FK → users.id, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | The user. Being the PK enforces **one current Rule per user**. If several Rules are allowed later (Q17), the PK becomes `(user_id, rule_id)` in one migration. |
| `rule_id` | `smallint` | No | FK → rules.id, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | The current Rule. |
| `assigned_at` | `datetime2(3)` | No | No | No | Not Specified | When this Rule was given. |
| `assigned_by_user_id` | `uniqueidentifier` | No | FK → users.id, delete behavior Not Specified in design; implementation: NO ACTION | Yes | Not Specified | Who gave it. NULL means the system (registration, the age job, the Family module). |

**Constraints:**

- Not Specified (no CHECK or unique constraint is stated for this table beyond its keys)

**Indexes:**

IX `(rule_id)` for "all Parents" type queries.

**Relationships:**

`user_id` → `users.users.id` (foreign key); `rule_id` → `users.rules.id` (foreign key); `assigned_by_user_id` → `users.users.id` (foreign key)

**Notes (from source):**

Every change here also writes a row to `user_rule_history`.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_user_rule_assignments` (user_id)
- **Foreign keys:** `FK_user_rule_assignments_rules_rule_id` (rule_id) → `users.rules(id)` NO ACTION; `FK_user_rule_assignments_users_assigned_by_user_id` (assigned_by_user_id) → `users.users(id)` NO ACTION; `FK_user_rule_assignments_users_user_id` (user_id) → `users.users(id)` NO ACTION
- **Other indexes:** `ix_user_rule_assignments_assigned_by` (assigned_by_user_id) — **not in the design (supports a foreign key)**; `ix_user_rule_assignments_rule_id` (rule_id)

<a id="t-users_user_rule_history"></a>
### 2.10 `users.user_rule_history`

**Table kind:** Log (append-only)

**Purpose / description (from source):**

**Purpose:** an append-only log of every Rule change, with the reason. It answers "why is this user a Parent?" and supports audits. Rows are never updated or deleted.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `bigint IDENTITY` | Yes | No | No | Not Specified | Auto-increment, because this is a growing log. |
| `user_id` | `uniqueidentifier` | No | FK → users.id, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | Whose Rule changed. |
| `from_rule_id` | `smallint` | No | FK → rules.id, delete behavior Not Specified in design; implementation: NO ACTION | Yes | Not Specified | The previous Rule. NULL for the first assignment at registration. |
| `to_rule_id` | `smallint` | No | FK → rules.id, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | The new Rule. |
| `reason` | `varchar(30)` | No | No | No | Not Specified | Why it changed: registration, first dependent added (→ Parent), last dependent removed (Parent → Adult), birthday (Child → Teen → Adult), or staff assigning/removing the officer Rule. |
| `related_family_link_id` | `uniqueidentifier` | No | Logical → family.family_links.id (no FK; other module) | Yes | Not Specified | For `DependentAdded` / `LastDependentUnlinked`: which family link caused the change. NULL for other reasons. No FK because Family is another module. |
| `changed_at` | `datetime2(3)` | No | No | No | Not Specified | When the change happened. |
| `changed_by_user_id` | `uniqueidentifier` | No | FK → users.id, delete behavior Not Specified in design; implementation: NO ACTION | Yes | Not Specified | Who caused it. NULL = the system. |

**Constraints:**

- `reason`: CHECK Registered, DependentAdded, LastDependentUnlinked, AgeTransition, OfficerAssigned, OfficerRemoved

**Indexes:**

IX `(user_id, changed_at DESC)` to show a user's history, newest first.

**Relationships:**

`user_id` → `users.users.id` (foreign key); `from_rule_id` → `users.rules.id` (foreign key); `to_rule_id` → `users.rules.id` (foreign key); `related_family_link_id` → `family.family_links.id` (logical reference); `changed_by_user_id` → `users.users.id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_user_rule_history` (id)
- **Foreign keys:** `FK_user_rule_history_rules_from_rule_id` (from_rule_id) → `users.rules(id)` NO ACTION; `FK_user_rule_history_rules_to_rule_id` (to_rule_id) → `users.rules(id)` NO ACTION; `FK_user_rule_history_users_changed_by_user_id` (changed_by_user_id) → `users.users(id)` NO ACTION; `FK_user_rule_history_users_user_id` (user_id) → `users.users(id)` NO ACTION
- **Other indexes:** `IX_user_rule_history_changed_by_user_id` (changed_by_user_id) — **not in the design (supports a foreign key)**; `IX_user_rule_history_from_rule_id` (from_rule_id) — **not in the design (supports a foreign key)**; `IX_user_rule_history_to_rule_id` (to_rule_id) — **not in the design (supports a foreign key)**; `ix_user_rule_history_user_changed` (user_id, changed_at DESC)
- **CHECK constraints:** `ck_user_rule_history_reason`
- **Identity columns:** `id`
- **Difference from the design:** the design lists only IX `(user_id, changed_at DESC)`; the three single-column foreign-key indexes are extra.

<a id="t-users_user_logins"></a>
### 2.12 `users.user_logins` (from ASP.NET Core Identity; replaces `external_logins`)

**Table kind:** Entity (ASP.NET Core Identity login table with extra columns)

**Purpose / description (from source):**

**Purpose:** links an account to a Google or Apple identity, for "Sign in with Google/Apple". It is Identity's `AspNetUserLogins` table (renamed), with four extra columns of ours. Each account can have **at most one** social identity (C4).

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `login_provider` | `nvarchar(128)` | Yes (part 1) | No | No | Not Specified | *(Identity)* Which provider. |
| `provider_key` | `nvarchar(128)` | Yes (part 2) | No | No | Not Specified | *(Identity)* The provider's permanent user id (the `sub` claim). Used to find the account at login. Emails can change; this id does not. The two-column PK means one Google/Apple identity belongs to one account only. |
| `provider_display_name` | `nvarchar(max)` | No | No | Yes | Not Specified | *(Identity)* Optional label for the provider. Not used. |
| `user_id` | `uniqueidentifier` | No | FK → users.id, RESTRICT (SQL Server: NO ACTION) | No | Not Specified | *(Identity, plus our unique index)* The account. Unique, so one account has one social identity only. |
| `provider_email` | `nvarchar(254)` | No | No | No | Not Specified | The email the provider returned. Used to detect "an account with this email already exists" (SocialEmailExists). |
| `is_private_relay` | `bit` | No | No | No | Not Specified | `1` when Apple gave a hidden relay address instead of the real one. Such an address must not be matched to an existing account by email. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | When the identity was linked. |
| `last_used_at` | `datetime2(3)` | No | No | Yes | Not Specified | Last successful login with this provider. NULL until first use after linking. |

**Constraints:**

- `login_provider`: PK part 1; CHECK Google, Apple
- `user_id`: FK → users.id (RESTRICT), UQ

**Indexes:**

PK `(login_provider, provider_key)` (one account per Google/Apple identity); UQ `(user_id)` (one identity per account).

**Relationships:**

`user_id` → `users.users.id` (foreign key)

**Notes (from source):**

The last four columns (`provider_email`, `is_private_relay`, `created_at`, `last_used_at`) are ours, added through a custom Identity login class.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_user_logins` (login_provider, provider_key)
- **Foreign keys:** `FK_user_logins_users_user_id` (user_id) → `users.users(id)` NO ACTION
- **Unique indexes:** `ux_user_logins_user_id` (user_id)
- **CHECK constraints:** `ck_user_logins_provider`
- **Column defaults:** `created_at` = `SYSUTCDATETIME()`

<a id="t-users_otp_challenges"></a>
### 2.13 `users.otp_challenges`

**Table kind:** Entity

**Purpose / description (from source):**

**Purpose:** each one-time code sent by email: on registration, every login, password reset, dependent creation and email change. It also keeps the form data of a registration **before** the account exists (encrypted), so the account is created only after the code is correct.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Challenge id. The app returns it to the client, which sends it back with the code. |
| `purpose` | `varchar(25)` | No | No | No | Not Specified | What the code is for. A code for one purpose cannot be used for another. |
| `target_email` | `nvarchar(254)` | No | No | No | Not Specified | Where the code was sent. For `EmailChange` it is the **new** address; for `DependentCreation` it is the child's address. |
| `user_id` | `uniqueidentifier` | No | FK → users.id, delete behavior Not Specified in design; implementation: NO ACTION | Yes | Not Specified | The account concerned. NULL for `Registration` (the account does not exist yet). |
| `initiated_by_user_id` | `uniqueidentifier` | No | FK → users.id, delete behavior Not Specified in design; implementation: NO ACTION | Yes | Not Specified | The Parent who started a `DependentCreation` and will type the code. NULL otherwise. |
| `code_hash` | `binary(32)` | No | No | No | Not Specified | HMAC-SHA-256 of the code. The code itself is never stored, so a database leak does not reveal valid codes. |
| `expires_at` | `datetime2(3)` | No | No | No | Not Specified | Code expiry (`otp.expiry_seconds`, 180 s). |
| `attempt_count` | `tinyint` | No | No | No | `0` | Wrong codes typed for this challenge. |
| `resend_count` | `tinyint` | No | No | No | `0` | How many times the user asked to resend. Limited by `otp.max_resends`. |
| `consumed_at` | `datetime2(3)` | No | No | Yes | Not Specified | When the code was used successfully. A consumed code cannot be used again (single use). NULL = not used yet. |
| `pending_payload` | `varbinary(max)` | No | No | Yes | Not Specified | **Encrypted** form data waiting for the code (for example the registration form). Cleared once used. NULL when there is nothing to keep. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | When the challenge was created (the first code was sent). |
| `last_sent_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() | When a code was last sent for this challenge: creation or the latest resend. Drives the resend cooldown and the request-window limit. Added by migration `AddOtpChallengeLastSentAt` (existing rows are set to `created_at`). |

**Constraints:**

- `purpose`: CHECK Registration, Login, PasswordReset, DependentCreation, EmailChange

**Indexes:**

IX `(target_email, purpose, created_at DESC)` to find the latest challenge for an address; IX `(target_email, last_sent_at)` to count the codes sent to an address in the request window; IX `(expires_at)` for the clean-up job; IX `(user_id)` for the FK.

**Relationships:**

`user_id` → `users.users.id` (foreign key); `initiated_by_user_id` → `users.users.id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_otp_challenges` (id)
- **Foreign keys:** `FK_otp_challenges_users_initiated_by_user_id` (initiated_by_user_id) → `users.users(id)` NO ACTION; `FK_otp_challenges_users_user_id` (user_id) → `users.users(id)` NO ACTION
- **Other indexes:** `ix_otp_challenges_expires_at` (expires_at); `ix_otp_challenges_initiated_by_user_id` (initiated_by_user_id) — **not in the design (supports a foreign key)**; `ix_otp_challenges_target_last_sent` (target_email, last_sent_at) — **not in the design (request-window limit)**; `ix_otp_challenges_target_purpose_created` (target_email, purpose, created_at DESC); `ix_otp_challenges_user_id` (user_id)
- **CHECK constraints:** `ck_otp_challenges_purpose`
- **Column defaults:** `attempt_count` = `0`; `resend_count` = `0`; `created_at` = `SYSUTCDATETIME()`; `last_sent_at` = `SYSUTCDATETIME()`

<a id="t-users_verification_lockouts"></a>
### 2.14 `users.verification_lockouts`

**Table kind:** Entity (failure counter / lock)

**Purpose / description (from source):**

**Purpose:** counts failed verification attempts and locks further attempts for a while. Two kinds: wrong OTP codes for an email address, and wrong attempts in Add Dependent for a Parent. **It deliberately has no FK**, because an email may not belong to any account yet.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `scope` | `varchar(20)` | Yes (part 1) | No | No | Not Specified | What is being limited. **All OTP purposes share one `OtpEmail` counter** (C2), so a user cannot get around a lock by switching from login to password reset. |
| `scope_key` | `varchar(64)` | Yes (part 2) | No | No | Not Specified | Who is limited: the hex SHA-256 of the normalised email (for `OtpEmail`) or of the Parent's user id (for `AddDependent`). Hashing avoids storing email addresses in clear in this table. |
| `failed_count` | `tinyint` | No | No | No | Not Specified | Failures in a row. Reset after a success or when the lock expires. |
| `last_failed_at` | `datetime2(3)` | No | No | Yes | Not Specified | Time of the last failure. NULL if none yet. |
| `locked_until` | `datetime2(3)` | No | No | Yes | Not Specified | Blocked until this time (`otp.lock_minutes` or `add_dependent.lock_minutes`, 10). NULL = not locked. |
| `updated_at` | `datetime2(3)` | No | No | No | `SYSUTCDATETIME()` (implementation; design: Not Specified) | Last change. Used to clean up old rows. |

**Constraints:**

- `scope`: PK part 1; CHECK OtpEmail, AddDependent

**Indexes:**

IX `(locked_until)` for the clean-up job.

**Relationships:**

None stated in the source.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_verification_lockouts` (scope, scope_key)
- **Foreign keys:** none (references to other modules are logical)
- **Other indexes:** `ix_verification_lockouts_locked_until` (locked_until)
- **CHECK constraints:** `ck_verification_lockouts_scope`
- **Column defaults:** `updated_at` = `SYSUTCDATETIME()`

<a id="t-users_user_sessions"></a>
### 2.15 `users.user_sessions`

**Table kind:** Entity

**Purpose / description (from source):**

**Purpose:** one row per signed-in device or browser. It stores a hash of the refresh token so the app can keep the user signed in, show active sessions, and log out one device or all devices. Used by login, logout, token refresh and password change.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Session id (also placed in the access token). |
| `user_id` | `uniqueidentifier` | No | FK → users.id, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | Whose session. |
| `client_type` | `varchar(6)` | No | No | No | Not Specified | Which client. Each has its own timeout setting. |
| `device_id` | `varchar(100)` | No | No | Yes | Not Specified | The mobile device id. NULL for web. |
| `refresh_token_hash` | `binary(32)` | No | No | No | Not Specified | SHA-256 of the refresh token. The token itself stays only on the device. On refresh the app hashes what it receives and looks it up. |
| `issued_at` | `datetime2(3)` | No | No | No | Not Specified | When the session started. |
| `last_used_at` | `datetime2(3)` | No | No | No | Not Specified | Last refresh. Used for the sliding expiry. |
| `expires_at` | `datetime2(3)` | No | No | No | Not Specified | `last_used_at` + `session.web_timeout_seconds` or `session.mobile_timeout_seconds` (default one year). It moves forward on each use (sliding, C3). |
| `revoked_at` | `datetime2(3)` | No | No | Yes | Not Specified | When the session was ended. NULL = still valid (if not expired). |
| `revoked_reason` | `varchar(30)` | No | No | Yes | Not Specified | Why it ended. Filled together with `revoked_at`. |

**Constraints:**

- `client_type`: CHECK Web, Mobile
- `refresh_token_hash`: UQ
- `revoked_reason`: CHECK UserLogout, PasswordChanged, SystemRevoked

**Indexes:**

UQ `refresh_token_hash`; filtered IX `(user_id) WHERE revoked_at IS NULL` to list or revoke a user's active sessions; IX `(expires_at)` for clean-up.

**Relationships:**

`user_id` → `users.users.id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_user_sessions` (id)
- **Foreign keys:** `FK_user_sessions_users_user_id` (user_id) → `users.users(id)` NO ACTION
- **Unique indexes:** `ux_user_sessions_token_hash` (refresh_token_hash)
- **Other indexes:** `ix_user_sessions_expires_at` (expires_at); `ix_user_sessions_user_active` (user_id) WHERE ([revoked_at] IS NULL)
- **CHECK constraints:** `ck_user_sessions_client_type`; `ck_user_sessions_revoked_reason`

<a id="t-users_quick_login_registrations"></a>
### 2.16 `users.quick_login_registrations`

**Table kind:** Entity

**Purpose / description (from source):**

**Purpose:** "Quick Login" on mobile: after a normal login, the user can turn on fast login with the phone's PIN or biometrics. The phone creates a key pair; the server stores only the **public key**. Next time the phone signs a server challenge with the private key. Only one user per device at a time.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Registration id. |
| `user_id` | `uniqueidentifier` | No | FK → users.id, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | The user who enabled Quick Login. |
| `device_id` | `varchar(100)` | No | No | No | Not Specified | The phone. Only one **enabled** registration per device, so a shared phone has one Quick Login user. Old disabled rows are kept. |
| `platform` | `varchar(7)` | No | No | No | Not Specified | Phone platform. |
| `public_key` | `varbinary(512)` | No | No | No | Not Specified | The device's public key (SubjectPublicKeyInfo format), used to verify signatures. **No PIN is stored** (G10); the PIN never leaves the phone. |
| `key_algorithm` | `varchar(10)` | No | No | No | Not Specified | Signature algorithm, for example `ES256`. |
| `key_fingerprint` | `binary(32)` | No | No | No | Not Specified | SHA-256 of the public key. Stops the same key being registered twice. |
| `challenge_nonce` | `binary(32)` | No | No | Yes | Not Specified | The random value the phone must sign at the next Quick Login. One-time; cleared after use. NULL when no login is in progress. |
| `challenge_expires_at` | `datetime2(3)` | No | No | Yes | Not Specified | The nonce is only valid until this time. |
| `is_enabled` | `bit` | No | No | No | Not Specified | Is Quick Login on for this device and user. The CHECK keeps it consistent with `revoked_at`. |
| `enabled_at` | `datetime2(3)` | No | No | No | Not Specified | When it was turned on. |
| `last_used_at` | `datetime2(3)` | No | No | Yes | Not Specified | Last successful Quick Login. NULL until first use. |
| `revoked_at` | `datetime2(3)` | No | No | Yes | Not Specified | When it was turned off. NULL while enabled. |
| `revoked_reason` | `varchar(25)` | No | No | Yes | Not Specified | Why it was turned off: by the user, after a password change, because another user enabled Quick Login on the same phone, or by the system. |

**Constraints:**

- `device_id`: filtered UQ WHERE is_enabled = 1
- `platform`: CHECK iOS, Android
- `key_fingerprint`: UQ
- `is_enabled`: CHECK (is_enabled = 1 AND revoked_at IS NULL) OR (is_enabled = 0 AND revoked_at IS NOT NULL)
- `revoked_reason`: CHECK UserDisabled, PasswordChanged, ReplacedByOtherUser, SystemRevoked

**Indexes:**

filtered UQ `(device_id) WHERE is_enabled = 1`; UQ `key_fingerprint`; IX `(user_id)`.

**Relationships:**

`user_id` → `users.users.id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_quick_login_registrations` (id)
- **Foreign keys:** `FK_quick_login_registrations_users_user_id` (user_id) → `users.users(id)` NO ACTION
- **Unique indexes:** `ux_quick_login_device_enabled` (device_id) WHERE ([is_enabled]=(1)); `ux_quick_login_key_fingerprint` (key_fingerprint)
- **Other indexes:** `ix_quick_login_user_id` (user_id)
- **CHECK constraints:** `ck_quick_login_platform`; `ck_quick_login_revoked_reason`; `ck_quick_login_state`

<a id="t-users_login_audit"></a>
### 2.17 `users.login_audit`

**Table kind:** Log (append-only)

**Purpose / description (from source):**

**Purpose:** an append-only log of every login attempt, successful or not. Used for security investigation and support ("why can't I log in?"). It can grow large, so it is purged after a retention period.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `bigint IDENTITY` | Yes | No | No | Not Specified | Auto-increment log id. |
| `user_id` | `uniqueidentifier` | No | FK → users.id, delete behavior Not Specified in design; implementation: NO ACTION | Yes | Not Specified | The account, if known. NULL when the email does not match any account. |
| `login_method` | `varchar(12)` | No | No | No | Not Specified | How the user tried to log in. |
| `outcome` | `varchar(30)` | No | No | No | Not Specified | The result. Lets support see exactly why a login failed. |
| `email_masked` | `nvarchar(254)` | No | No | Yes | Not Specified | The email typed, partly hidden (for example `s***@gmail.com`), as the privacy requirements ask. NULL for Quick Login. |
| `client_type` | `varchar(6)` | No | No | No | Not Specified | Which client was used. |
| `device_id` | `varchar(100)` | No | No | Yes | Not Specified | Mobile device id. NULL for web. |
| `ip_address` | `varchar(45)` | No | No | Yes | Not Specified | Caller's IP address (45 characters fits IPv6). Nullable until the logging policy (Q16) says whether it may be stored. |
| `occurred_at` | `datetime2(3)` | No | No | No | Not Specified | When the attempt happened. |

**Constraints:**

- `login_method`: CHECK PasswordOtp, Google, Apple, QuickLogin
- `outcome`: CHECK Success, InvalidCredentials, InvalidOtp, Locked, Inactive, SocialEmailExists, ... (final list fixed in code review)
- `client_type`: CHECK Web, Mobile

**Indexes:**

IX `(user_id, occurred_at DESC)` for a user's login history; IX `(occurred_at)` for the retention purge.

**Relationships:**

`user_id` → `users.users.id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_login_audit` (id)
- **Foreign keys:** `FK_login_audit_users_user_id` (user_id) → `users.users(id)` NO ACTION
- **Other indexes:** `ix_login_audit_occurred_at` (occurred_at); `ix_login_audit_user_occurred` (user_id, occurred_at DESC)
- **CHECK constraints:** `ck_login_audit_client_type`; `ck_login_audit_method`; `ck_login_audit_outcome`
- **Identity columns:** `id`
- **Difference from the design:** `ip_address` exists but is never filled (logging policy Q16 is open); `email_masked` is filled with a masked address.

<a id="t-users_roles"></a>
### 2.18.1 `users.roles` (Identity: `AspNetRoles`)

**Table kind:** Entity (ASP.NET Core Identity; empty in Phase 1)

**Purpose / description (from source):**

Identity table `AspNetRoles` renamed to snake_case; one of the Identity tables that stay empty in Phase 1 (source section 2.18).

ASP.NET Core Identity's `IdentityDbContext` always creates these. They are renamed to snake_case, use Guid user/role ids and RESTRICT deletes. **Business Rules are never stored here**; Rules use `rules` / `user_rule_assignments`.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Id of a future **security** role (for example a staff admin). |
| `name` | `nvarchar(256)` | No | No | Yes | Not Specified | Role name. |
| `normalized_name` | `nvarchar(256)` | No | No | Yes | Not Specified | Upper-case name for lookups; no duplicate roles. |
| `concurrency_stamp` | `nvarchar(max)` | No | No | Yes | Not Specified | Identity's concurrency check. |

**Constraints:**

- `normalized_name`: filtered UQ (IS NOT NULL)

**Indexes:**

No separate index list in the source for this table. Indexes stated in the attribute key column:

- `normalized_name`: filtered UQ (IS NOT NULL)

**Relationships:**

referenced by `users.user_roles.role_id` (foreign key); referenced by `users.role_claims.role_id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_roles` (id)
- **Foreign keys:** none (references to other modules are logical)
- **Unique indexes:** `RoleNameIndex` (normalized_name) WHERE ([normalized_name] IS NOT NULL)

<a id="t-users_user_roles"></a>
### 2.18.2 `users.user_roles` (Identity: `AspNetUserRoles`)

**Table kind:** Junction (ASP.NET Core Identity; empty in Phase 1)

**Purpose / description (from source):**

Identity table `AspNetUserRoles` renamed to snake_case; one of the Identity tables that stay empty in Phase 1 (source section 2.18).

ASP.NET Core Identity's `IdentityDbContext` always creates these. They are renamed to snake_case, use Guid user/role ids and RESTRICT deletes. **Business Rules are never stored here**; Rules use `rules` / `user_rule_assignments`.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `user_id` | `uniqueidentifier` | Yes (part 1) | FK → users.id, RESTRICT (Identity tables use RESTRICT deletes, source section 2.18) | No | Not Specified | Which user has the role. |
| `role_id` | `uniqueidentifier` | Yes (part 2) | FK → roles.id, RESTRICT (Identity tables use RESTRICT deletes, source section 2.18) | No | Not Specified | Which role. |

**Constraints:**

- `role_id`: PK part 2, FK → roles.id; IX

**Indexes:**

Not Specified in the source beyond the primary key shown above in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

`user_id` → `users.users.id` (foreign key); `role_id` → `users.roles.id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_user_roles` (user_id, role_id)
- **Foreign keys:** `FK_user_roles_roles_role_id` (role_id) → `users.roles(id)` NO ACTION; `FK_user_roles_users_user_id` (user_id) → `users.users(id)` NO ACTION
- **Other indexes:** `IX_user_roles_role_id` (role_id)

<a id="t-users_role_claims"></a>
### 2.18.3 `users.role_claims` (Identity: `AspNetRoleClaims`)

**Table kind:** Entity (ASP.NET Core Identity; empty in Phase 1)

**Purpose / description (from source):**

Identity table `AspNetRoleClaims` renamed to snake_case; one of the Identity tables that stay empty in Phase 1 (source section 2.18).

ASP.NET Core Identity's `IdentityDbContext` always creates these. They are renamed to snake_case, use Guid user/role ids and RESTRICT deletes. **Business Rules are never stored here**; Rules use `rules` / `user_rule_assignments`.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `int IDENTITY` | Yes | No | No | Not Specified | Row id. |
| `role_id` | `uniqueidentifier` | No | FK → roles.id, RESTRICT (Identity tables use RESTRICT deletes, source section 2.18) | No | Not Specified | The role. |
| `claim_type` | `nvarchar(max)` | No | No | Yes | Not Specified | A permission name given to the role. |
| `claim_value` | `nvarchar(max)` | No | No | Yes | Not Specified | Its value. |

**Constraints:**

- `role_id`: FK → roles.id; IX

**Indexes:**

Not Specified in the source beyond the primary key shown above in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

`role_id` → `users.roles.id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_role_claims` (id)
- **Foreign keys:** `FK_role_claims_roles_role_id` (role_id) → `users.roles(id)` NO ACTION
- **Other indexes:** `IX_role_claims_role_id` (role_id)
- **Identity columns:** `id`

<a id="t-users_user_claims"></a>
### 2.18.4 `users.user_claims` (Identity: `AspNetUserClaims`)

**Table kind:** Entity (ASP.NET Core Identity; empty in Phase 1)

**Purpose / description (from source):**

Identity table `AspNetUserClaims` renamed to snake_case; one of the Identity tables that stay empty in Phase 1 (source section 2.18).

ASP.NET Core Identity's `IdentityDbContext` always creates these. They are renamed to snake_case, use Guid user/role ids and RESTRICT deletes. **Business Rules are never stored here**; Rules use `rules` / `user_rule_assignments`.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `int IDENTITY` | Yes | No | No | Not Specified | Row id. |
| `user_id` | `uniqueidentifier` | No | FK → users.id, RESTRICT (Identity tables use RESTRICT deletes, source section 2.18) | No | Not Specified | The user. |
| `claim_type` | `nvarchar(max)` | No | No | Yes | Not Specified | Extra claim for one user. Unused in Phase 1. |
| `claim_value` | `nvarchar(max)` | No | No | Yes | Not Specified | Its value. |

**Constraints:**

- `user_id`: FK → users.id; IX

**Indexes:**

Not Specified in the source beyond the primary key shown above in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

`user_id` → `users.users.id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_user_claims` (id)
- **Foreign keys:** `FK_user_claims_users_user_id` (user_id) → `users.users(id)` NO ACTION
- **Other indexes:** `IX_user_claims_user_id` (user_id)
- **Identity columns:** `id`

<a id="t-users_user_tokens"></a>
### 2.18.5 `users.user_tokens` (Identity: `AspNetUserTokens`)

**Table kind:** Entity (ASP.NET Core Identity; empty in Phase 1)

**Purpose / description (from source):**

Identity table `AspNetUserTokens` renamed to snake_case; one of the Identity tables that stay empty in Phase 1 (source section 2.18).

ASP.NET Core Identity's `IdentityDbContext` always creates these. They are renamed to snake_case, use Guid user/role ids and RESTRICT deletes. **Business Rules are never stored here**; Rules use `rules` / `user_rule_assignments`.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `user_id` | `uniqueidentifier` | Yes (part 1) | FK → users.id, RESTRICT (Identity tables use RESTRICT deletes, source section 2.18) | No | Not Specified | The user. |
| `login_provider` | `nvarchar(128)` | Yes (part 2) | No | No | Not Specified | Who issued the token. |
| `name` | `nvarchar(128)` | Yes (part 3) | No | No | Not Specified | Token name. |
| `value` | `nvarchar(max)` | No | No | Yes | Not Specified | Token value. **Not used** for OTP codes or refresh tokens (those are in `otp_challenges` and `user_sessions`). |

**Constraints:**

- Not Specified (no CHECK or unique constraint is stated for this table beyond its keys)

**Indexes:**

Not Specified in the source beyond the primary key shown above in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

`user_id` → `users.users.id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_user_tokens` (user_id, login_provider, name)
- **Foreign keys:** `FK_user_tokens_users_user_id` (user_id) → `users.users(id)` NO ACTION

<a id="t-users_user_credentials-removed"></a>
### 2.11 `users.user_credentials` (removed in revision 2, not counted)

**Table kind:** Removed table (no longer part of the schema).

Revision 1 kept the password in a separate table. With ASP.NET Core Identity the password and its lockout counters are columns of `users.users` (section 2.1):

| Revision 1 column | Now |
|---|---|
| `password_hash` | `users.password_hash` (NULL = social-only account) |
| `password_changed_at` | `users.password_changed_at` |
| `failed_login_count` | `users.access_failed_count` |
| `locked_until` | `users.lockout_end` |
| `row_version`, `created_at`, `updated_at` | the user row's own columns |

---

<a id="module-notifications"></a>
## 3. Module Notifications

**Schema:** `notifications` · **Tables:** 4 (source states 4)

**Module description (from source):**

The in-app notification centre and the outbox that sends emails, SMS and push messages. Users & Identity and Family use it.

<a id="t-notifications_notification_templates"></a>
### 3.1 `notifications.notification_templates`

**Table kind:** Lookup

**Purpose / description (from source):**

**Purpose:** the list of message types (MSG001-MSG005 from the SRS). It does not hold the texts (they are in application resource files); it holds the **behaviour**: is the message mandatory, does it appear in the in-app list.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `code` | `varchar(20)` | Yes | No | No | Not Specified | The message code, for example `MSG001`. Code refers to it directly, so a readable PK is used instead of a number. |
| `category` | `varchar(12)` | No | No | No | Not Specified | Decides whether user opt-outs apply. `Account` and `Security` (OTP, password) are always sent. `Marketing` and `Newsletter` are sent only if the user opted in (G14). |
| `shows_in_app` | `bit` | No | No | No | Not Specified | `1` = also create a row in the in-app notification list. `0` = email/SMS only (for example an OTP). |
| `description` | `nvarchar(250)` | No | No | Yes | Not Specified | Internal note on when the message is used. |
| `is_active` | `bit` | No | No | No | Not Specified | Switch a message type off without a deploy. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Audit (0.2). |
| `updated_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Audit (0.2). |

**Constraints:**

- `category`: CHECK Account, Security, Marketing, Newsletter

**Indexes:**

only the PK.

**Relationships:**

referenced by `notifications.template_code` and `notification_deliveries.template_code`.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_notification_templates` (code)
- **Foreign keys:** none (references to other modules are logical)
- **CHECK constraints:** `ck_notification_templates_category`
- **Column defaults:** `created_at` = `SYSUTCDATETIME()`; `updated_at` = `SYSUTCDATETIME()`
- **Seed data present:** none (the table is created empty)
- **Difference from the design:** the design describes MSG001–MSG005; none are seeded (their categories are not stated in the source).

<a id="t-notifications_notifications"></a>
### 3.2 `notifications.notifications`

**Table kind:** Entity

**Purpose / description (from source):**

**Purpose:** the user's in-app notification centre (UC020): the list with read/unread state, Delete and Clear All.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `bigint IDENTITY` | Yes | No | No | Not Specified | Auto-increment (high volume). |
| `user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | No | Not Specified | Who receives the notification. No FK because Users & Identity is another module. |
| `template_code` | `varchar(20)` | No | FK → notification_templates.code, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | Which message. The app picks the text in the user's language from resources. |
| `parameters_json` | `nvarchar(max)` | No | No | Yes | Not Specified | Values to put in the text (for example the dependent's name). **Never secrets** such as a generated password. NULL when the text needs no values. |
| `is_read` | `bit` | No | No | No | `0` | Read/unread state, for the badge counter. |
| `read_at` | `datetime2(3)` | No | No | Yes | Not Specified | When it was read. NULL while unread. |
| `deleted_at` | `datetime2(3)` | No | No | Yes | Not Specified | Soft delete for Delete and Clear All. NULL = visible. The row is kept for history. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | When the notification was created (list order). |

**Constraints:**

- `parameters_json`: CHECK ISJSON(parameters_json) = 1

**Indexes:**

filtered IX `(user_id, created_at DESC) WHERE deleted_at IS NULL` for the list; filtered IX `(user_id) WHERE is_read = 0 AND deleted_at IS NULL` for the unread counter.

**Relationships:**

`user_id` → `users.users.id` (logical reference); `template_code` → `notifications.notification_templates.code` (foreign key); referenced by `notifications.notification_deliveries.notification_id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_notifications` (id)
- **Foreign keys:** `FK_notifications_notification_templates_template_code` (template_code) → `notifications.notification_templates(code)` NO ACTION
- **Other indexes:** `ix_notifications_template_code` (template_code) — **not in the design (supports a foreign key)**; `ix_notifications_user_created` (user_id, created_at DESC) WHERE ([deleted_at] IS NULL); `ix_notifications_user_unread` (user_id) WHERE ([is_read]=(0) AND [deleted_at] IS NULL)
- **CHECK constraints:** `ck_notifications_parameters_json`
- **Column defaults:** `is_read` = `0`; `created_at` = `SYSUTCDATETIME()`
- **Identity columns:** `id`

<a id="t-notifications_notification_deliveries"></a>
### 3.3 `notifications.notification_deliveries`

**Table kind:** Outbox

**Purpose / description (from source):**

**Purpose:** the outbox. One row per message to send by email, SMS or push. A background worker sends pending rows and retries failures. One in-app notification can produce several deliveries (for example email + push).

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `bigint IDENTITY` | Yes | No | No | Not Specified | Auto-increment. |
| `notification_id` | `bigint` | No | FK → notifications.id, SET NULL | Yes | Not Specified | The in-app notification this delivery belongs to. NULL for messages with no in-app row (OTP, generated password). SET NULL keeps the delivery record if the notification row is ever removed. |
| `user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | Yes | Not Specified | The recipient account. NULL when there is no account yet (registration OTP). |
| `template_code` | `varchar(20)` | No | FK → notification_templates.code, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | Which message. |
| `channel` | `varchar(5)` | No | No | No | Not Specified | How to send it. |
| `recipient_masked` | `nvarchar(254)` | No | No | No | Not Specified | The address, partly hidden, for support screens. The real address is only inside the encrypted payload. |
| `payload_encrypted` | `varbinary(max)` | No | No | Yes | Not Specified | Encrypted content to send (real address, rendered text, maybe an OTP). **Cleared after the message is `Sent`**, so secrets do not stay in the database. |
| `status` | `varchar(8)` | No | No | No | Not Specified | Delivery state. The worker picks up `Pending` rows. |
| `attempt_count` | `tinyint` | No | No | No | `0` | How many send attempts so far. Used to stop retrying. |
| `next_attempt_at` | `datetime2(3)` | No | No | Yes | Not Specified | When to retry (back-off). NULL when no retry is planned. |
| `sent_at` | `datetime2(3)` | No | No | Yes | Not Specified | When the provider accepted the message. |
| `last_error` | `nvarchar(500)` | No | No | Yes | Not Specified | Last error from the provider, for troubleshooting. |
| `provider_message_id` | `varchar(100)` | No | No | Yes | Not Specified | The id the email/SMS provider gave, to match bounce or delivery reports. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | When the delivery was queued. |

**Constraints:**

- `channel`: CHECK Email, Sms, Push
- `status`: CHECK Pending, Sent, Failed

**Indexes:**

IX `(status, next_attempt_at)` so the worker finds the next messages to send; IX `(notification_id)` for the FK; IX `(user_id, created_at DESC)` for a user's delivery history.

**Relationships:**

`notification_id` → `notifications.notifications.id` (foreign key); `user_id` → `users.users.id` (logical reference); `template_code` → `notifications.notification_templates.code` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_notification_deliveries` (id)
- **Foreign keys:** `FK_notification_deliveries_notification_templates_template_code` (template_code) → `notifications.notification_templates(code)` NO ACTION; `FK_notification_deliveries_notifications_notification_id` (notification_id) → `notifications.notifications(id)` SET NULL
- **Other indexes:** `ix_notification_deliveries_notification_id` (notification_id); `ix_notification_deliveries_status_next_attempt` (status, next_attempt_at); `ix_notification_deliveries_template_code` (template_code) — **not in the design (supports a foreign key)**; `ix_notification_deliveries_user_created` (user_id, created_at DESC)
- **CHECK constraints:** `ck_notification_deliveries_channel`; `ck_notification_deliveries_status`
- **Column defaults:** `attempt_count` = `0`; `created_at` = `SYSUTCDATETIME()`
- **Identity columns:** `id`

<a id="t-notifications_push_device_tokens"></a>
### 3.4 `notifications.push_device_tokens` (conditional)

**Table kind:** Entity (conditional)

**Purpose / description (from source):**

**Purpose:** the push token of each user's phone, needed to send push notifications. **Conditional:** built only if a push provider is chosen (Q13).

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Row id. |
| `user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | No | Not Specified | Whose phone. |
| `device_id` | `varchar(100)` | No | No | No | Not Specified | The phone. One token per user per device; a new token replaces the old one. |
| `platform` | `varchar(7)` | No | No | No | Not Specified | Which push service to use (APNs or FCM). |
| `token` | `nvarchar(500)` | No | No | No | Not Specified | The token the push service gave the app. |
| `is_active` | `bit` | No | No | No | Not Specified | `0` when the push service says the token is no longer valid. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | When the token was registered. |
| `last_seen_at` | `datetime2(3)` | No | No | Yes | Not Specified | Last time the app confirmed the token. Used to clean up old tokens. |

**Constraints:**

- `user_id`: logical → users.users.id; UQ with device_id
- `device_id`: UQ (user_id, device_id)
- `platform`: CHECK iOS, Android

**Indexes:**

UQ `(user_id, device_id)`; IX `(token)` to deactivate a token that the push service rejects.

**Relationships:**

`user_id` → `users.users.id` (logical reference)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_push_device_tokens` (id)
- **Foreign keys:** none (references to other modules are logical)
- **Unique indexes:** `ux_push_device_tokens_user_device` (user_id, device_id)
- **Other indexes:** `ix_push_device_tokens_token` (token)
- **CHECK constraints:** `ck_push_device_tokens_platform`
- **Column defaults:** `created_at` = `SYSUTCDATETIME()`

---

<a id="module-family"></a>
## 4. Module Family

**Schema:** `family` · **Tables:** 1 (source states 1)

**Module description (from source):**


<a id="t-family_family_links"></a>
### 4.1 `family.family_links`

**Table kind:** Entity

**Purpose / description (from source):**

**Purpose:** links a guardian (Parent) to a dependent (child or teen), with history (UC013-UC016). A link is created when a Parent creates a dependent account, scans their QR code or types their code. Unlinking keeps the row with status `Unlinked`.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Link id. Also stored in `users.user_rule_history.related_family_link_id`. |
| `guardian_user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | No | Not Specified | The Parent. The CHECK stops a user linking to themself. |
| `dependent_user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | No | Not Specified | The child or teen. |
| `status` | `varchar(8)` | No | No | No | Not Specified | Current state. Only `Active` links give the guardian rights over the dependent. |
| `link_method` | `varchar(10)` | No | No | No | Not Specified | How the link was made: the Parent created the account, scanned the QR code, or typed the code. |
| `linked_at` | `datetime2(3)` | No | No | No | Not Specified | When the link was made. |
| `unlinked_at` | `datetime2(3)` | No | No | Yes | Not Specified | When the link ended. Must be NULL while `Active` and filled when `Unlinked`. |
| `unlinked_by_user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | Yes | Not Specified | Who ended the link (guardian or dependent). |
| `unlink_reason` | `varchar(20)` | No | No | Yes | Not Specified | Whether the guardian removed the dependent or the dependent (a Teen) removed themself. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Audit (0.2). |
| `updated_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Audit (0.2). |
| `created_by_user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | Yes | Not Specified | Audit (0.2). |
| `updated_by_user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | Yes | Not Specified | Audit (0.2). |
| `row_version` | `rowversion` | No | No | No | Not Specified | Concurrency (0.2): the guardian and the teen might both act on the link. |

**Constraints:**

- `guardian_user_id`: logical → users.users.id; CHECK guardian_user_id <> dependent_user_id
- `status`: CHECK Active, Unlinked
- `link_method`: CHECK Created, QrScan, ManualCode
- `unlinked_at`: CHECK (status = 'Active') = (unlinked_at IS NULL)
- `unlink_reason`: CHECK GuardianUnlinked, SelfUnlinked

**Indexes:**

**filtered UQ `(guardian_user_id, dependent_user_id) WHERE status = 'Active'`**: the same pair cannot be linked twice at once (ERR014), but can be linked again after unlinking. IX `(guardian_user_id, status)` for "my dependents"; IX `(dependent_user_id, status)` for "my guardians".

**Relationships:**

`guardian_user_id` → `users.users.id` (logical reference); `dependent_user_id` → `users.users.id` (logical reference); `unlinked_by_user_id` → `users.users.id` (logical reference); `created_by_user_id` → `users.users.id` (logical reference); `updated_by_user_id` → `users.users.id` (logical reference); referenced by `users.user_rule_history.related_family_link_id` (logical reference)

**Notes (from source):**

There is no limit on the number of guardians or dependents.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_family_links` (id)
- **Foreign keys:** none (references to other modules are logical)
- **Unique indexes:** `ux_family_links_active_pair` (guardian_user_id, dependent_user_id) WHERE ([status]='Active')
- **Other indexes:** `ix_family_links_dependent_status` (dependent_user_id, status); `ix_family_links_guardian_status` (guardian_user_id, status)
- **CHECK constraints:** `ck_family_links_link_method`; `ck_family_links_not_self`; `ck_family_links_status`; `ck_family_links_unlink_reason`; `ck_family_links_unlinked_at`
- **Column defaults:** `created_at` = `SYSUTCDATETIME()`; `updated_at` = `SYSUTCDATETIME()`
- **Difference from the design:** `created_by_user_id` / `updated_by_user_id` / `unlinked_by_user_id` are plain columns (logical references); the audit columns are not filled automatically yet because Family has no current-user port.

---

<a id="module-cms"></a>
## 5. Module Cms

**Schema:** `cms` · **Tables:** 11 (source states 11)

**Module description (from source):**

A local **read cache** of the external CMS (static pages, exhibitions, news/updates) and of Home-page events, plus the onboarding log. A Worker job copies the CMS data every 24 hours. The apps read from this cache, so they keep working if the CMS is down.

<a id="t-cms_content_pages"></a>
### 5.1 `cms.content_pages`

**Table kind:** Cache

**Purpose / description (from source):**

**Purpose:** static pages (About, Terms, Privacy, FAQ...) stored as JSON blocks, one row per page per language (UC018 and similar).

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `page_key` | `varchar(50)` | Yes (part 1) | No | No | Not Specified | Which page, for example `terms`. |
| `locale` | `char(2)` | Yes (part 2) | No | No | Not Specified | Language of this copy. |
| `payload` | `nvarchar(max)` | No | No | No | Not Specified | The page content as JSON, rendered by the apps. |
| `source_hash` | `varchar(64)` | No | No | No | Not Specified | See 5.0. |
| `is_published` | `bit` | No | No | No | Not Specified | See 5.0. |
| `source_updated_at` | `datetime2(3)` | No | No | Yes | Not Specified | See 5.0. |
| `fetched_at` | `datetime2(3)` | No | No | No | Not Specified | See 5.0. |

**Constraints:**

- `locale`: PK part 2; CHECK ar, en
- `payload`: CHECK ISJSON(payload) = 1

**Indexes:**

Not Specified in the source beyond the primary key shown above in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

None stated in the source.

**Notes (from source):**

No `source_id`: the page key itself identifies the page.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_content_pages` (page_key, locale)
- **Foreign keys:** none (references to other modules are logical)
- **CHECK constraints:** `ck_content_pages_locale`; `ck_content_pages_payload_json`

<a id="t-cms_exhibition_nodes"></a>
### 5.2 `cms.exhibition_nodes`

**Table kind:** Cache

**Purpose / description (from source):**

**Purpose:** the tree that organises exhibitions (Wing → Gallery → Cluster), for the Explore screen (UC009-UC010).

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Node id. |
| `parent_id` | `uniqueidentifier` | No | FK → exhibition_nodes.id (self-reference), RESTRICT (SQL Server: NO ACTION) | Yes | Not Specified | The parent node. NULL for the top level (a Wing). RESTRICT: a node with children cannot be deleted. |
| `node_type` | `varchar(8)` | No | No | No | Not Specified | Level in the tree. Values may change once the CMS model is confirmed. |
| `sort_order` | `smallint` | No | No | No | Not Specified | Order among siblings. |
| `source_id` | `varchar(100) (proposed; type not fixed in source)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). The item's id in the CMS. The sync job uses it to find the local row to update. |
| `source_hash` | `varchar(64)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). SHA-256 (hex) of the item's content. If it has not changed, the sync skips the row (less work). |
| `is_published` | `bit` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). 1 = show in the apps. The sync sets 0 when the item disappears from the CMS (instead of deleting it). |
| `source_updated_at` | `datetime2(3)` | No | No | Yes | Not Specified | Shared Cms cache column (section 5.0). Last-modified time reported by the CMS, if it provides one. |
| `fetched_at` | `datetime2(3)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). When the sync last wrote this row. |

**Constraints:**

- `node_type`: CHECK Wing, Gallery, Cluster (provisional)
- `source_id`: UQ

**Indexes:**

IX `(parent_id)` to load children; UQ `source_id`.

**Relationships:**

`parent_id` → `cms.exhibition_nodes.id` (foreign key); referenced by `cms.exhibition_nodes.parent_id` (foreign key); referenced by `cms.exhibition_node_translations.node_id` (foreign key); referenced by `cms.exhibitions.node_id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_exhibition_nodes` (id)
- **Foreign keys:** `FK_exhibition_nodes_exhibition_nodes_parent_id` (parent_id) → `cms.exhibition_nodes(id)` NO ACTION
- **Unique indexes:** `ux_exhibition_nodes_source_id` (source_id)
- **Other indexes:** `ix_exhibition_nodes_parent_id` (parent_id)
- **CHECK constraints:** `ck_exhibition_nodes_node_type`

<a id="t-cms_exhibition_node_translations"></a>
### 5.3 `cms.exhibition_node_translations`

**Table kind:** Translation

**Purpose / description (from source):**

**Purpose:** node names in Arabic and English.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `node_id` | `uniqueidentifier` | Yes (part 1) | FK → exhibition_nodes.id, CASCADE | No | Not Specified | The node. |
| `locale` | `char(2)` | Yes (part 2) | No | No | Not Specified | Language. |
| `name` | `nvarchar(250)` | No | No | No | Not Specified | Name shown in the app. |

**Constraints:**

- `locale`: PK part 2, CHECK ar, en

**Indexes:**

Not Specified in this table's section (translation tables follow the section 5.0 rule below) in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

`node_id` → `cms.exhibition_nodes.id` (foreign key)

**Translation rule:** one row per item per language. PK (parent id, locale); `locale char(2)` CHECK `ar, en`; FK to the parent with CASCADE.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_exhibition_node_translations` (node_id, locale)
- **Foreign keys:** `FK_exhibition_node_translations_exhibition_nodes_node_id` (node_id) → `cms.exhibition_nodes(id)` CASCADE
- **CHECK constraints:** `ck_exhibition_node_translations_locale`

<a id="t-cms_exhibitions"></a>
### 5.4 `cms.exhibitions`

**Table kind:** Cache

**Purpose / description (from source):**

**Purpose:** each exhibition shown in Explore and on Home (trending list), with media, availability and target age.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Exhibition id. |
| `node_id` | `uniqueidentifier` | No | FK → exhibition_nodes.id, delete behavior Not Specified in design; implementation: NO ACTION | Yes | Not Specified | Where it sits in the tree. NULL if not placed. |
| `category` | `varchar(7)` | No | No | Yes | Not Specified | Exhibition category; values to be confirmed with the CMS. |
| `image_url` | `nvarchar(500) (proposed; type not fixed in source)` | No | No | Yes | Not Specified | Main image. |
| `video_url` | `nvarchar(500)` | No | No | Yes | Not Specified | Optional video. |
| `availability_from` | `date` | No | No | Yes | Not Specified | First day it is open. NULL = no start limit. |
| `availability_to` | `date` | No | No | Yes | Not Specified | Last day. NULL = no end. |
| `is_trending` | `bit` | No | No | No | Not Specified | Show in the Home "trending" list. |
| `trending_order` | `int` | No | No | Yes | Not Specified | Position in the trending list. NULL when not trending. |
| `target_age_min` | `tinyint` | No | No | Yes | Not Specified | Youngest recommended age. |
| `target_age_max` | `tinyint` | No | No | Yes | Not Specified | Oldest recommended age. |
| `sort_order` | `smallint` | No | No | No | Not Specified | Order in lists. |
| `source_id` | `varchar(100) (proposed; type not fixed in source)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). The item's id in the CMS. The sync job uses it to find the local row to update. |
| `source_hash` | `varchar(64)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). SHA-256 (hex) of the item's content. If it has not changed, the sync skips the row (less work). |
| `is_published` | `bit` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). 1 = show in the apps. The sync sets 0 when the item disappears from the CMS (instead of deleting it). |
| `source_updated_at` | `datetime2(3)` | No | No | Yes | Not Specified | Shared Cms cache column (section 5.0). Last-modified time reported by the CMS, if it provides one. |
| `fetched_at` | `datetime2(3)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). When the sync last wrote this row. |

**Constraints:**

- `category`: provisional
- `source_id`: UQ

**Indexes:**

IX `(is_published, node_id)` for Explore; filtered IX `(trending_order) WHERE is_trending = 1` for Home; UQ `source_id`.

**Relationships:**

`node_id` → `cms.exhibition_nodes.id` (foreign key); referenced by `cms.exhibition_translations.exhibition_id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_exhibitions` (id)
- **Foreign keys:** `FK_exhibitions_exhibition_nodes_node_id` (node_id) → `cms.exhibition_nodes(id)` NO ACTION
- **Unique indexes:** `ux_exhibitions_source_id` (source_id)
- **Other indexes:** `IX_exhibitions_node_id` (node_id) — **not in the design (supports a foreign key)**; `ix_exhibitions_published_node` (is_published, node_id); `ix_exhibitions_trending_order` (trending_order) WHERE ([is_trending]=(1))

<a id="t-cms_exhibition_translations"></a>
### 5.5 `cms.exhibition_translations`

**Table kind:** Translation

**Purpose / description (from source):**

**Purpose:** exhibition texts in each language.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `exhibition_id` | `uniqueidentifier` | Yes (part 1) | FK → exhibitions.id, CASCADE | No | Not Specified | The exhibition. |
| `locale` | `char(2)` | Yes (part 2) | No | No | Not Specified | Language. |
| `name` | `nvarchar(250)` | No | No | No | Not Specified | Title. |
| `description` | `nvarchar(max)` | No | No | Yes | Not Specified | Long description. |
| `location` | `nvarchar(max)` | No | No | Yes | Not Specified | Where in the building. |
| `price` | `nvarchar(max)` | No | No | Yes | Not Specified | Price as text (the CMS sends formatted text, not a number). |
| `target_audience` | `nvarchar(max)` | No | No | Yes | Not Specified | Who it is for, as text. |
| `duration` | `nvarchar(max)` | No | No | Yes | Not Specified | Expected visit time, as text. |
| `disclaimer` | `nvarchar(max)` | No | No | Yes | Not Specified | Warnings or notes. |

**Constraints:**

- `locale`: PK part 2, CHECK ar, en

**Indexes:**

Not Specified in this table's section (translation tables follow the section 5.0 rule below) in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

`exhibition_id` → `cms.exhibitions.id` (foreign key)

**Translation rule:** one row per item per language. PK (parent id, locale); `locale char(2)` CHECK `ar, en`; FK to the parent with CASCADE.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_exhibition_translations` (exhibition_id, locale)
- **Foreign keys:** `FK_exhibition_translations_exhibitions_exhibition_id` (exhibition_id) → `cms.exhibitions(id)` CASCADE
- **CHECK constraints:** `ck_exhibition_translations_locale`

<a id="t-cms_update_categories"></a>
### 5.6 `cms.update_categories`

**Table kind:** Cache

**Purpose / description (from source):**

**Purpose:** categories for news and announcements (filter chips in the Updates screen).

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `smallint` | Yes | No | No | Not Specified in design; implementation: IDENTITY | Category id. |
| `name_en` | `nvarchar(100)` | No | No | No | Not Specified | English name. |
| `name_ar` | `nvarchar(100)` | No | No | No | Not Specified | Arabic name. |
| `source_id` | `varchar(100) (proposed; type not fixed in source)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). The item's id in the CMS. The sync job uses it to find the local row to update. |
| `source_hash` | `varchar(64)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). SHA-256 (hex) of the item's content. If it has not changed, the sync skips the row (less work). |
| `is_published` | `bit` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). 1 = show in the apps. The sync sets 0 when the item disappears from the CMS (instead of deleting it). |
| `source_updated_at` | `datetime2(3)` | No | No | Yes | Not Specified | Shared Cms cache column (section 5.0). Last-modified time reported by the CMS, if it provides one. |
| `fetched_at` | `datetime2(3)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). When the sync last wrote this row. |

**Constraints:**

- `source_id`: UQ

**Indexes:**

Not Specified in the source beyond the primary key shown above in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

referenced by `cms.updates.category_id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_update_categories` (id)
- **Foreign keys:** none (references to other modules are logical)
- **Unique indexes:** `ux_update_categories_source_id` (source_id)
- **Identity columns:** `id`
- **Seed data present:** none (the table is created empty)
- **Difference from the design:** `id` is an IDENTITY column (the design states only `smallint` PK).

<a id="t-cms_updates"></a>
### 5.7 `cms.updates`

**Table kind:** Cache

**Purpose / description (from source):**

**Purpose:** news items and announcements (UC011-UC012).

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Item id. |
| `update_type` | `varchar(12)` | No | No | No | Not Specified | Kind of item. |
| `category_id` | `smallint` | No | FK → update_categories.id, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | Its category. |
| `image_url` | `nvarchar(500) (proposed; type not fixed in source)` | No | No | Yes | Not Specified | Optional image. |
| `published_at` | `datetime2(3)` | No | No | No | Not Specified | Publication date shown to users; list order. |
| `source_id` | `varchar(100) (proposed; type not fixed in source)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). The item's id in the CMS. The sync job uses it to find the local row to update. |
| `source_hash` | `varchar(64)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). SHA-256 (hex) of the item's content. If it has not changed, the sync skips the row (less work). |
| `is_published` | `bit` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). 1 = show in the apps. The sync sets 0 when the item disappears from the CMS (instead of deleting it). |
| `source_updated_at` | `datetime2(3)` | No | No | Yes | Not Specified | Shared Cms cache column (section 5.0). Last-modified time reported by the CMS, if it provides one. |
| `fetched_at` | `datetime2(3)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). When the sync last wrote this row. |

**Constraints:**

- `update_type`: CHECK News, Announcement
- `source_id`: UQ

**Indexes:**

IX `(is_published, published_at DESC)` for the newest-first list; IX on `category_id` for the FK.

**Relationships:**

`category_id` → `cms.update_categories.id` (foreign key); referenced by `cms.update_translations.update_id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_updates` (id)
- **Foreign keys:** `FK_updates_update_categories_category_id` (category_id) → `cms.update_categories(id)` NO ACTION
- **Unique indexes:** `ux_updates_source_id` (source_id)
- **Other indexes:** `ix_updates_category_id` (category_id); `ix_updates_published_published_at` (is_published, published_at DESC)
- **CHECK constraints:** `ck_updates_update_type`

<a id="t-cms_update_translations"></a>
### 5.8 `cms.update_translations`

**Table kind:** Translation

**Purpose / description (from source):**


**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `update_id` | `uniqueidentifier` | Yes (part 1) | FK → updates.id, CASCADE | No | Not Specified | The item. |
| `locale` | `char(2)` | Yes (part 2) | No | No | Not Specified | Language. |
| `title` | `nvarchar(250)` | No | No | No | Not Specified | Headline. |
| `brief` | `nvarchar(max)` | No | No | Yes | Not Specified | Short summary for the list. |
| `body` | `nvarchar(max)` | No | No | Yes | Not Specified | Full text. |

**Constraints:**

- `locale`: PK part 2, CHECK ar, en

**Indexes:**

Not Specified in this table's section (translation tables follow the section 5.0 rule below) in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

`update_id` → `cms.updates.id` (foreign key)

**Translation rule:** one row per item per language. PK (parent id, locale); `locale char(2)` CHECK `ar, en`; FK to the parent with CASCADE.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_update_translations` (update_id, locale)
- **Foreign keys:** `FK_update_translations_updates_update_id` (update_id) → `cms.updates(id)` CASCADE
- **CHECK constraints:** `ck_update_translations_locale`

<a id="t-cms_events"></a>
### 5.9 `cms.events` (tentative)

**Table kind:** Cache (tentative)

**Purpose / description (from source):**

**Purpose:** events shown on the Home page (G8). **Tentative**: the source system is not known yet (Q2).

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Event id. |
| `source_system` | `varchar(50)` | No | No | No | Not Specified | Which external system the event came from. Two systems could use the same ids, so uniqueness is on the pair. |
| `starts_at` | `datetime2(3)` | No | No | No | Not Specified | Start time. |
| `ends_at` | `datetime2(3)` | No | No | Yes (proposed; nullability not fixed in source) | Not Specified | End time. |
| `image_url` | `nvarchar(500) (proposed; type not fixed in source)` | No | No | Yes | Not Specified | Image. |
| `raw_payload` | `nvarchar(max)` | No | No | Yes (proposed; nullability not fixed in source) | Not Specified | The original record, kept so new fields can be used without a schema change. |
| `source_id` | `varchar(100) (proposed; type not fixed in source)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). The item's id in the CMS. The sync job uses it to find the local row to update. |
| `source_hash` | `varchar(64)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). SHA-256 (hex) of the item's content. If it has not changed, the sync skips the row (less work). |
| `is_published` | `bit` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). 1 = show in the apps. The sync sets 0 when the item disappears from the CMS (instead of deleting it). |
| `source_updated_at` | `datetime2(3)` | No | No | Yes | Not Specified | Shared Cms cache column (section 5.0). Last-modified time reported by the CMS, if it provides one. |
| `fetched_at` | `datetime2(3)` | No | No | No | Not Specified | Shared Cms cache column (section 5.0). When the sync last wrote this row. |

**Constraints:**

- `source_system`: UQ together with source_id
- `raw_payload`: CHECK ISJSON
- `source_id`: unique only together with `source_system` (UQ `(source_system, source_id)`), not alone.

**Indexes:**

UQ `(source_system, source_id)`; IX `(is_published, starts_at)` for upcoming events.

**Relationships:**

referenced by `cms.event_translations.event_id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_events` (id)
- **Foreign keys:** none (references to other modules are logical)
- **Unique indexes:** `ux_events_source_system_source_id` (source_system, source_id)
- **Other indexes:** `ix_events_published_starts_at` (is_published, starts_at)
- **CHECK constraints:** `ck_events_raw_payload_json`

<a id="t-cms_event_translations"></a>
### 5.10 `cms.event_translations` (tentative)

**Table kind:** Translation (tentative)

**Purpose / description (from source):**


**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `event_id` | `uniqueidentifier` | Yes (part 1) | FK → events.id, CASCADE | No | Not Specified | The event. |
| `locale` | `char(2)` | Yes (part 2) | No | No | Not Specified | Language. |
| `title` | `nvarchar(250)` | No | No | No | Not Specified | Title. |
| `description` | `nvarchar(max)` | No | No | Yes | Not Specified | Description. |

**Constraints:**

- `locale`: PK part 2, CHECK ar, en

**Indexes:**

Not Specified in this table's section (translation tables follow the section 5.0 rule below) in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

`event_id` → `cms.events.id` (foreign key)

**Translation rule:** one row per item per language. PK (parent id, locale); `locale char(2)` CHECK `ar, en`; FK to the parent with CASCADE.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_event_translations` (event_id, locale)
- **Foreign keys:** `FK_event_translations_events_event_id` (event_id) → `cms.events(id)` CASCADE
- **CHECK constraints:** `ck_event_translations_locale`

<a id="t-cms_onboarding_completions"></a>
### 5.11 `cms.onboarding_completions`

**Table kind:** Entity (application data, not cache)

**Purpose / description (from source):**

**Purpose:** records that a device finished the mobile onboarding screens, so they are not shown again (G12). This is application data, **not** cache. Guests (not signed in) are included.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `bigint IDENTITY` | Yes | No | No | Not Specified | Auto-increment. |
| `user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | Yes | Not Specified | The signed-in user, or NULL for a guest. |
| `device_id` | `varchar(100)` | No | No | No | Not Specified | The phone. Onboarding is per device. |
| `platform` | `varchar(7)` | No | No | Yes | Not Specified | Phone platform, if sent. |
| `completed_at` | `datetime2(3)` | No | No | No | Not Specified | When onboarding was finished. |

**Constraints:**

- Not Specified (no CHECK or unique constraint is stated for this table beyond its keys)

**Indexes:**

IX `(device_id)` (has this device finished?); IX `(user_id)`.

**Relationships:**

`user_id` → `users.users.id` (logical reference)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_onboarding_completions` (id)
- **Foreign keys:** none (references to other modules are logical)
- **Other indexes:** `ix_onboarding_completions_device_id` (device_id); `ix_onboarding_completions_user_id` (user_id)
- **CHECK constraints:** `ck_onboarding_completions_platform`
- **Identity columns:** `id`

---

<a id="module-support"></a>
## 6. Module Support

**Schema:** `support` · **Tables:** 4 (source states 4)

**Module description (from source):**

"Contact Us" on the website (UC019). In Phase 1 tickets are only submitted; there is no staff workflow yet.

<a id="t-support_ticket_types"></a>
### 6.1 `support.ticket_types`

**Table kind:** Lookup

**Purpose / description (from source):**

**Purpose:** the 5 request types from SRS list DDL01 (the "type of inquiry" dropdown).

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `smallint` | Yes | No | No | Not Specified | Fixed id from the seed. |
| `code` | `varchar(30)` | No | No | No | Not Specified | Stable key used by code. |
| `name_en` | `nvarchar(100)` | No | No | No | Not Specified | English label. |
| `name_ar` | `nvarchar(100)` | No | No | No | Not Specified | Arabic label. |
| `sort_order` | `smallint` | No | No | No | Not Specified | Dropdown order. |
| `is_active` | `bit` | No | No | No | Not Specified | Hide a type without deleting it. |

**Constraints:**

- `code`: UQ

**Indexes:**

Not Specified in the source beyond the primary key shown above in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

referenced by `support.support_tickets.ticket_type_id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_ticket_types` (id)
- **Foreign keys:** none (references to other modules are logical)
- **Unique indexes:** `ux_ticket_types_code` (code)
- **Seed data present:** none (the table is created empty)
- **Difference from the design:** the design says the 5 request types of SRS list DDL01 are seeded; the implementation seeds none (the list is not in the repository).

<a id="t-support_ticket_statuses"></a>
### 6.2 `support.ticket_statuses`

**Table kind:** Lookup

**Purpose / description (from source):**

**Purpose:** the possible ticket states. Only `Submitted` is seeded now; a lookup table (instead of a CHECK) lets the staff workflow add states later without changing a constraint.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `code` | `varchar(30)` | Yes | No | No | Not Specified | The status, for example `Submitted`. Readable PK because code uses it directly. |
| `name_en` | `nvarchar(100)` | No | No | No | Not Specified | English label. |
| `name_ar` | `nvarchar(100)` | No | No | No | Not Specified | Arabic label. |
| `sort_order` | `smallint` | No | No | No | Not Specified | Display order. |
| `is_active` | `bit` | No | No | No | Not Specified | Retire a status. |

**Constraints:**

- Not Specified (no CHECK or unique constraint is stated for this table beyond its keys)

**Indexes:**

Not Specified in the source beyond the primary key shown above in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

referenced by `support.support_tickets.status_code` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_ticket_statuses` (code)
- **Foreign keys:** none (references to other modules are logical)
- **Seed data present (1 row(s)):** code="Submitted", name_en="Submitted", name_ar="تم الإرسال"
- **Difference from the design:** the Arabic label `تم الإرسال` was chosen by the implementation; the source gives no Arabic text.

<a id="t-support_support_tickets"></a>
### 6.3 `support.support_tickets`

**Table kind:** Entity

**Purpose / description (from source):**

**Purpose:** each Contact Us submission, from a signed-in user or a guest. It stores the contact details as typed (a snapshot), so the ticket stays correct even if the user later changes their profile.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Internal id. |
| `ticket_number` | `int` | No | No | No | `NEXT VALUE FOR support.ticket_number_seq` | The five-digit number shown to the user in the confirmation (G11). It comes from a sequence that stops (fails safely) when it runs out, instead of reusing numbers (Q3). |
| `ticket_type_id` | `smallint` | No | FK → ticket_types.id, delete behavior Not Specified in design; implementation: NO ACTION | No | Not Specified | Type of request. |
| `status_code` | `varchar(30)` | No | FK → ticket_statuses.code, delete behavior Not Specified in design; implementation: NO ACTION | No | `Submitted` | Current state. |
| `user_id` | `uniqueidentifier` | No | Logical → users.users.id (no FK; other module) | Yes | Not Specified | The signed-in user. NULL for a guest. |
| `first_name` | `nvarchar(250)` | No | No | No | Not Specified | Contact first name, as typed. |
| `last_name` | `nvarchar(250)` | No | No | No | Not Specified | Contact last name. |
| `email` | `nvarchar(254)` | No | No | No | Not Specified | Where to reply. |
| `mobile_country_id` | `smallint` | No | Logical → platform.country_calling_codes.id (no FK; other module) | No | Not Specified | Country of the mobile number. |
| `mobile_national_number` | `varchar(15)` | No | No | No | Not Specified | Mobile number. **Not unique**: one person may send many tickets. |
| `title` | `nvarchar(100)` | No | No | Yes | Not Specified | Subject. Deferred (Q15), so optional for now. |
| `description` | `nvarchar(2500)` | No | No | No | Not Specified | The message (text area limit 2500 from the SRS). |
| `submitted_at` | `datetime2(3)` | No | No | No | Not Specified | When the user pressed Submit. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Audit (0.2). |
| `updated_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Audit (0.2). |
| `row_version` | `rowversion` | No | No | No | Not Specified | Concurrency (0.2), for the future staff workflow. |

**Constraints:**

- `ticket_number`: UQ; default NEXT VALUE FOR support.ticket_number_seq; CHECK BETWEEN 10000 AND 99999
- `first_name`: same name CHECK as users (G13)
- `last_name`: same CHECK

**Indexes:**

UQ `ticket_number`; IX `(user_id, submitted_at DESC)` for "my tickets"; IX `(email)` to find a guest's tickets.

**Relationships:**

`ticket_type_id` → `support.ticket_types.id` (foreign key); `status_code` → `support.ticket_statuses.code` (foreign key); `user_id` → `users.users.id` (logical reference); `mobile_country_id` → `platform.country_calling_codes.id` (logical reference); referenced by `support.ticket_attachments.ticket_id` (foreign key)

**Notes (from source):**

The sequence `support.ticket_number_seq` is `START WITH 10000 MINVALUE 10000 MAXVALUE 99999 NO CYCLE`.

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_support_tickets` (id)
- **Foreign keys:** `FK_support_tickets_ticket_statuses_status_code` (status_code) → `support.ticket_statuses(code)` NO ACTION; `FK_support_tickets_ticket_types_ticket_type_id` (ticket_type_id) → `support.ticket_types(id)` NO ACTION
- **Unique indexes:** `ux_support_tickets_ticket_number` (ticket_number)
- **Other indexes:** `ix_support_tickets_email` (email); `ix_support_tickets_status_code` (status_code) — **not in the design (supports a foreign key)**; `ix_support_tickets_ticket_type_id` (ticket_type_id) — **not in the design (supports a foreign key)**; `ix_support_tickets_user_submitted` (user_id, submitted_at DESC)
- **CHECK constraints:** `ck_support_tickets_first_name`; `ck_support_tickets_last_name`; `ck_support_tickets_ticket_number`
- **Column defaults:** `ticket_number` = `NEXT VALUE FOR support.ticket_number_seq`; `status_code` = `'Submitted'`; `created_at` = `SYSUTCDATETIME()`; `updated_at` = `SYSUTCDATETIME()`

<a id="t-support_ticket_attachments"></a>
### 6.4 `support.ticket_attachments`

**Table kind:** Entity

**Purpose / description (from source):**

**Purpose:** files attached to a ticket (up to 5, max 3 MB each, allowed types from G11). The file itself is in object storage; the table stores its metadata.

**Attributes:**

| Attribute | Data Type | Primary Key | Foreign Key | Nullable | Default Value | Description |
|---|---|---|---|---|---|---|
| `id` | `uniqueidentifier` | Yes | No | No | Not Specified | Attachment id. |
| `ticket_id` | `uniqueidentifier` | No | FK → support_tickets.id, CASCADE | No | Not Specified | The ticket. CASCADE: attachments belong to the ticket. |
| `attachment_no` | `tinyint` | No | No | No | Not Specified | Position 1 to 5. The CHECK plus the unique pair makes it impossible to store a sixth file. |
| `file_name` | `nvarchar(255)` | No | No | No | Not Specified | Original file name, shown to staff. |
| `file_extension` | `varchar(5)` | No | No | No | Not Specified | Allowed types (G11). |
| `content_type` | `varchar(150)` | No | No | No | Not Specified | MIME type (for example `application/pdf`), for correct download. |
| `size_bytes` | `int` | No | No | No | Not Specified | File size; 3 MB limit. |
| `sha256` | `binary(32)` | No | No | No | Not Specified | File hash. Stops the same file being attached twice to one ticket and allows integrity checks. |
| `storage_key` | `nvarchar(500)` | No | No | No | Not Specified | Where the file is in object storage. |
| `created_at` | `datetime2(3)` | No | No | No | SYSUTCDATETIME() (section 0.2) | Upload time. |

**Constraints:**

- `attachment_no`: CHECK 1-5; UQ (ticket_id, attachment_no)
- `file_extension`: CHECK jpg, jpeg, png, pdf, pptx, doc, docx
- `size_bytes`: CHECK <= 3145728
- `sha256`: UQ (ticket_id, sha256)

**Indexes:**

Not Specified in the source beyond the primary key shown above in the approved design. The indexes that exist in the implementation are listed in the Implementation block below.

**Relationships:**

`ticket_id` → `support.support_tickets.id` (foreign key)

**Implementation (current database, read from the live schema):**

- **Primary key:** `PK_ticket_attachments` (id)
- **Foreign keys:** `FK_ticket_attachments_support_tickets_ticket_id` (ticket_id) → `support.support_tickets(id)` CASCADE
- **Unique indexes:** `ux_ticket_attachments_ticket_no` (ticket_id, attachment_no); `ux_ticket_attachments_ticket_sha256` (ticket_id, sha256)
- **CHECK constraints:** `ck_ticket_attachments_attachment_no`; `ck_ticket_attachments_file_extension`; `ck_ticket_attachments_size_bytes`
- **Column defaults:** `created_at` = `SYSUTCDATETIME()`

---

<a id="cross-module-references"></a>
## Cross-module references

Copied from source section 7. These columns store another module's id and have no foreign key.

| Column | In table | Points to (no FK) |
|---|---|---|
| `updated_by_user_id` | `platform.system_settings` | `users.users.id` |
| `mobile_country_id` | `users.external_user_profiles` | `platform.country_calling_codes.id` |
| `related_family_link_id` | `users.user_rule_history` | `family.family_links.id` |
| `user_id` | `notifications.notifications`, `notification_deliveries`, `push_device_tokens` | `users.users.id` |
| `guardian_user_id`, `dependent_user_id`, `unlinked_by_user_id`, `created_by_user_id`, `updated_by_user_id` | `family.family_links` | `users.users.id` |
| `user_id` | `cms.onboarding_completions` | `users.users.id` |
| `user_id` | `support.support_tickets` | `users.users.id` |
| `mobile_country_id` | `support.support_tickets` | `platform.country_calling_codes.id` |

Each of these is checked by the application through the owning module's `Contracts`, and an integrity job reports (never deletes) orphans.

