# Platform module

Renamed from *Settings*. Owns general ilmi application configuration, shared application-level reference data, and general file attachments.
Schema: `platform`.

| Table | Purpose |
|---|---|
| `system_settings` | Runtime configuration (OTP limits, lock durations, pending-activation minutes, ticket limits, job intervals) |
| `country_calling_codes` | 245 countries and territories: calling code (shared codes allowed), mobile number length range, default Saudi Arabia (moved here from the old Settings module) |

Not owned here, on purpose:
- **Accessibility modes** are managed by the Frontend only. There is no table, entity, repository or configuration for them.
- **Job executions** live in a separate external job database. Ilmi has no entity, DbSet or migration for them.
  If the Worker must talk to that database, it does so through an adapter outside this module's persistence model (open decision).
- **User language / email-notification preference** is part of the user's own data (`users.user_settings`, Users & Identity).
- **Linking attachments to an entity** (for example `support.ticket_attachments`) belongs to the module that owns the entity.

| Project | Layer | May reference |
|---|---|---|
| `Ilmi.Modules.Platform.Contracts` | Public surface (country catalogue, attachments directory) | nothing |
| `Ilmi.Modules.Platform.Domain` | Entities, value objects, enums | SharedKernel |
| `Ilmi.Modules.Platform.Application` | Use cases, ports | own Domain, own Contracts, SharedKernel, other modules' **Contracts** |
| `Ilmi.Modules.Platform.Infrastructure` | `PlatformDbContext`, configurations, migrations (schema `platform`), external adapters | own Application |
| `Ilmi.Modules.Platform.Presentation` | Controllers, requests/responses | own Application, own Contracts |

## Attachments

All endpoints need a session (`IlmiSession` bearer token, registered by Users & Identity); without one they answer 401.

| Method | Route | Who | Success | Main errors |
|---|---|---|---|---|
| POST | `api/attachments` (multipart, field `file`) | any signed-in user | 201 + metadata | 400 `attachment.empty` / `too_large` / `type_not_allowed` / `validation.failed`, 413 `request.too_large` (> 3.5 MiB), 503 |
| GET | `api/attachments/{id}` | any signed-in user | 200 + metadata | 404 `attachment.not_found` |
| GET | `api/attachments/{id}/content` | any signed-in user | 200 file (`Content-Disposition: attachment`, `X-Content-Type-Options: nosniff`, stored content type) | 404 `attachment.not_found` / `attachment.content_missing`, 503 |
| DELETE | `api/attachments/{id}` | the uploader only (others get 404) | 204 (soft delete) | 404 `attachment.not_found` |

- **Limits** (`AttachmentOptions`, checked at start-up with `ValidateOnStart`): 3 MB per file; jpg, jpeg, png, pdf, pptx, doc, docx. The stored content type comes from the server's extension map, never from the client.
- **Other modules** use `Platform.Contracts.Services.IAttachmentDirectory` (`GetAsync`, `GetManyAsync`, `MarkDeletedAsync`). It is an existence check: read authorization belongs to the module that links the attachment.
- **Storage** (`IFileStorage`): `storage_path` is a relative key (`attachments/{yyyy}/{MM}/{id}.{ext}`), resolved by the adapter against its root.
  - **Development** stores files in a local folder: `Attachments:LocalStorage:RootPath` (absolute, outside the web and content roots; set it with user-secrets). Without a setting, a folder under the OS temp folder is used.
  - **Every other environment** answers 503 `integration.not_configured` until a production adapter exists (future task F001).
- Physical clean-up of deleted or orphan files is future task F002.

Status: entities, EF Core configurations, migrations `InitialPlatform` and `AddAttachments` (generated, applied manually), DI extensions `AddPlatformApplication`, `AddPlatformInfrastructure`, `AddPlatformPresentation`, tests in `tests/Ilmi.Modules.Platform.Tests`. The table is seeded by migration `SeedCountryCallingCodes` (245 regions from libphonenumber and CLDR, see `CountryCallingCodeSeed.cs`). The SRS list DDL03 (63 countries) is not in the repository: which countries the dropdown should offer, and whether the SRS row numbers must be the ids, is still open.
