# Tasks: General Attachments

**Feature:** `001-attachments`
**Inputs:** [spec.md](spec.md), [plan.md](plan.md), [docs/Development-Guidelines.md](../../docs/Development-Guidelines.md). § = guideline section, MR = Mandatory Rule.
**Format:** `- [ ] T### [P?] [Story] description (guideline)`. `[P]` = can run in parallel with the other `[P]` tasks of the same phase (different files, no dependency). Stories: US1 upload, US2 details and download, US3 delete, US4 contract for other modules.
**Scope:** Platform only. No task touches Support or `support.ticket_attachments`.

> **بالمصري:** دي قايمة الشغل بالترتيب، طبقة طبقة، وكلها جوه Platform. كل task مكتوب جنبها القاعدة اللي ماشية عليها من الـ guidelines. علامة `[P]` معناها إن الـ task دي ممكن تتعمل في نفس الوقت مع غيرها. وفي الآخر فيه 2 tasks مستقبلية برّه الـ feature دي: الـ storage بتاع الـ production، وتنضيف الفايلات.

---

## Phase 0: Gate (before any code)

- [x] T000 C1 (multipart), C3 (limits) and C5 (storage) answered; guests excluded; ticket linking out of scope; `Ilmi.Modules.Platform.Tests` approved (2026-12-03).
- [x] T001 D2 approved; access rule decided (read: any signed-in user; delete: uploader only); spec.md **Status: Approved** (2026-12-03). (MR6, §7.3)
- [x] T002 Read the Users & Identity use cases, `MeController`, `ApiResults`, `Authentication.cs`, `CountryDirectory` and the Platform configurations before starting. (MR1, MR2)
- [x] T003 Record D1 + D2 in `Development-Guidelines.md` §7.2 as "file endpoints are an exception". (MR10)

## Phase 1: Domain

- [x] T010 [P] [US1] Add `Attachment` in `Platform.Domain/Entities/Attachment.cs`: `sealed`, private constructor, private setters, `public static Result<Attachment> Create(string originalFileName, string fileExtension, string contentType, long sizeBytes, byte[]? sha256, Guid? uploadedBy, DateTime now)`. The id comes from `SequentialGuid.Create()`; the entity sets `StoredFileName` = `{id:N}.{ext}` and `StoragePath` = `attachments/{yyyy}/{MM}/{StoredFileName}`. Summary: `platform.attachments: ...`. (§3.2, §4.1, §4.2)
- [x] T011 [P] [US3][US4] Add `Attachment.MarkDeleted(Guid? deletedBy, DateTime now)`. It returns `void` and is idempotent. Add `bool IsUploadedBy(Guid userId)`. (§3.2 behaviour and boolean methods)
- [x] T012 [P] [US1] Add `PlatformErrors` at the Domain root: `attachment.file_name_required`, `attachment.extension_invalid`, `attachment.content_type_required`, `attachment.size_invalid`, `attachment.hash_invalid`. (§4.6)

## Phase 2: Contracts

- [x] T020 [P] [US4] Add `Platform.Contracts/Dtos/AttachmentInfoDto.cs` as a `sealed record`, with no entities. (§2.4, §5.3)
- [x] T021 [P] [US4] Add `Platform.Contracts/Services/IAttachmentDirectory.cs` with `GetAsync`, `GetManyAsync` and `MarkDeletedAsync`, each with `CancellationToken ct = default`. (§2.4, §8.2)

## Phase 3: Application

- [x] T030 [US1] Add `Abstractions/Ports.cs` with:
  - `IAttachmentRepository`: `void Add`, `FindActiveAsync(id)` (no tracking), `FindActiveManyAsync(ids)` (no tracking), `GetActiveForUpdateAsync(id)` (tracked);
  - `IFileStorage`: `SaveAsync`, `OpenReadAsync`;
  - `IUnitOfWork`, `UniqueConstraintViolationException`, `ICurrentUser`, and `ExternalIntegrationException` (module-local copies, plan section 3).

  Stage 1 adds only the persistence ports (`IAttachmentRepository`, `IUnitOfWork`, `UniqueConstraintViolationException`), because the repository implements them; Stage 2 adds the rest. (§5.6, §5.5, §8.1)
  - [x] Stage 1 part: persistence ports added (2026-12-03).
  - [x] Stage 2 part (2026-12-03): `IFileStorage`, `ICurrentUser`, `ExternalIntegrationException`.
- [x] T031 [P] [US1] Add `AttachmentOptions`, registered as a singleton: `MaxSizeBytes = 3145728`; `AllowedExtensions = jpg, jpeg, png, pdf, pptx, doc, docx`; and the extension→MIME map for those 7. (§4.6, §5.6)
- [x] T032 [P] [US1] Add `Common/AttachmentErrors.cs`: `attachment.empty`, `attachment.too_large`, `attachment.type_not_allowed`, `attachment.not_found`, `attachment.content_missing`, and `Unauthenticated`. (§5.5)
- [x] T033 [P] [US1][US2] Add `Dtos/Dtos.cs`: `AttachmentDto` (no storage path), `AttachmentContent` (DTO + `Stream`), and the `Mapping` extensions. No AutoMapper. (§5.3)
- [x] T034 [US1] Add `UploadAttachmentCommand(Stream Content, string FileName, string ContentType, long SizeBytes)`, with its validator and handler, in `Commands/Attachments/AttachmentCommands.cs`. Flow:
  1. require `ICurrentUser.UserId`;
  2. validate;
  3. check the options;
  4. build the path;
  5. hash while saving;
  6. `Attachment.Create`;
  7. `uow.SaveChangesAsync`;
  8. return `AttachmentDto`.

  Time comes from `TimeProvider`. (§5.2, §5.4, §5.5, §8.6)
- [x] T035 [US3] In the same file, add `DeleteAttachmentCommand(Guid Id)` and its handler: `GetActiveForUpdateAsync`, then `IsUploadedBy(current user)` (otherwise `attachment.not_found`), then `MarkDeleted`, then save, then return `Unit`. `attachment.not_found` covers missing, deleted and not-owned. (§5.2, §5.5)
- [x] T036 [US2] Add `GetAttachmentQuery(Guid Id)` and `GetAttachmentContentQuery(Guid Id)` with their handlers in `Queries/Attachments/AttachmentQueries.cs`. They require a signed-in user but do **no ownership check**; they use `FindActiveAsync`. The content handler opens the stream **last**; a null result gives `attachment.content_missing`. (§5.2, plan section 3.1)
- [x] T037 [US4] Add `Services/AttachmentDirectory.cs` implementing `IAttachmentDirectory` through the repository and the unit of work. (§2.4, §5.7)
- [x] T038 Add `DependencyInjection.AddPlatformApplication(...)`. Handlers and validators are registered by scanning; the contract with `AddScoped`; `AttachmentOptions` as a singleton. (§2.6)

## Phase 4: Infrastructure

- [x] T040 [US1] Add `AttachmentConfiguration`: table `attachments`, `ValueGeneratedNever`, lengths, `.IsUnicode(false)` on the extension and content type, `binary(32)` hash, `SYSUTCDATETIME()` default on `uploaded_at`, default `0` on `is_deleted`, and the checks and indexes named per plan section 5. Add `DbSet<Attachment>`. (§6.1, §6.2)
- [x] T041 [P] [US1] Add `AttachmentRepository` (`AsNoTracking` for the `Find...` reads; tracked for `GetActiveForUpdateAsync`) and `UnitOfWork` (unique errors translated to `UniqueConstraintViolationException`), copied from Users. Register both in `AddPlatformInfrastructure`. (§6.4)
- [x] T042 [P] [US1] Add `UnconfiguredFileStorage` (throws `ExternalIntegrationException`), registered with `TryAddSingleton` as the default. (§2.6, §6.6)
- [x] T043 [P] [US1] Add `LocalFolderFileStorage` + `LocalFileStorageOptions` (Development only). At construction:
  - the root must be present and absolute;
  - the root must not be inside the web root or the content root;
  - the folder is created if missing.

  Every operation refuses a path outside the root. Content is never logged. (§6.6, §8.7, plan section 7)
- [x] T044 [US1] Update `AddPlatformInfrastructure(connectionString, LocalFileStorageOptions? localStorage = null)`: register `LocalFolderFileStorage` only when the options are given; otherwise the `TryAdd` default stays. (§2.6, §6.7)
- [x] T045 [US1] Generate **the only migration**, `AddAttachments`, with `--context PlatformDbContext`. Check that it creates `platform.attachments` only. Review `Up`/`Down` and the idempotent script. Do not apply it automatically. (§6.5)
  Generated 2026-12-03 as `20261203092711_AddAttachments`, **not applied**. `--startup-project` is the Infrastructure project, because `Ilmi.Api` does not reference `Microsoft.EntityFrameworkCore.Design` and `PlatformDbContextFactory` exists for this purpose. The script was shown to the reviewer; waiting for "continue".

## Phase 5: Presentation and Host

- [x] T050 [P] Add the module-local `ApiResults`, `PlatformAuth.SessionScheme = "IlmiSession"`, `HttpCurrentUser` and `IntegrationExceptionHandler` (503 `integration.not_configured`). (plan section 3, §7.3, §7.6)
- [x] T051 [US1][US2][US3] Add `AttachmentsController` (`[ApiController]`, `[Route("api/attachments")]`, `[Authorize(AuthenticationSchemes = PlatformAuth.SessionScheme)]`). Each action injects its handler with `[FromServices]`, and XML summaries describe the endpoints. (§7.1, §7.5)
  - `POST` takes `IFormFile file` and maps it to `UploadAttachmentCommand` (D1). It has `[RequestSizeLimit(MaxRequestBytes)]` and `[RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]` with `MaxRequestBytes = 3_670_016`, and returns `.ToCreated(this)`.
  - `GET {id:guid}` returns `.ToActionResult(this)`.
  - `GET {id:guid}/content` returns `File(stream, contentType, originalFileName)` on success (D2: `Content-Disposition: attachment`, and the action sets `X-Content-Type-Options: nosniff`), and ProblemDetails on failure.
  - `DELETE {id:guid}` returns `.ToNoContent(this)`.
- [x] T052 Add `DependencyInjection.AddPlatformPresentation()`: controllers from this assembly, `HttpCurrentUser`, `IntegrationExceptionHandler`. (§2.6)
- [x] T053 Update `Program.cs` (wiring only): call `AddPlatformApplication()` and `AddPlatformPresentation()`; `if (builder.Environment.IsDevelopment())`, pass `LocalFileStorageOptions` (from `Attachments:LocalStorage:RootPath`, `WebRootPath` and `ContentRootPath`) to `AddPlatformInfrastructure`. (§1, §2.6)
- [x] T054 [P] Put the Development root path in `appsettings.Development.json` or user-secrets, never `appsettings.json`. (§8.7)

## Phase 6: Tests (`Ilmi.Modules.Platform.Tests`, approved)

- [x] T060 Create `tests/Ilmi.Modules.Platform.Tests` (xUnit, `net10.0`, the same packages as `Ilmi.Modules.UsersIdentity.Tests`), add it to `Ilmi.sln`, and add a LocalDB fixture (`ILMI_TEST_SQLSERVER`). (§8.9, §6.8)
- [x] T061 [P] [US1][US3] `DomainTests`: `Attachment.Create` (valid, empty name, size 0) and `MarkDeleted` (sets the fields; idempotent). (§8.9)
- [x] T062 [P] [US1][US2][US3] `FlowTests` with a fake `IFileStorage`. Cover:
  - upload valid, empty, over 3 MB, wrong type, and no user;
  - **another signed-in user CAN** get the details and the content of a file;
  - **another signed-in user CANNOT** delete it: `attachment.not_found`, and the row is unchanged;
  - deleted and missing files give `attachment.not_found` for everyone;
  - content missing in storage.
- [x] T063 [US1][US2][US3] `HttpFlowTests`:
  - **401 on every endpoint** without a session;
  - 201/200/204 on the happy path;
  - another user: 200 on details and download, 404 on delete;
  - 413 above 3.5 MiB;
  - download: the bytes match the upload, `Content-Type` is the stored value (not the client's), `Content-Disposition` starts with `attachment`, and `X-Content-Type-Options: nosniff` is present;
  - 503 when `UnconfiguredFileStorage` is active.

  (§7.4)
- [x] T064 [P] [US4] `IAttachmentDirectory` tests: get / get-many skip deleted and missing; `MarkDeletedAsync` is idempotent and records the actor.
- [x] T065 [P] [US1] `LocalFolderFileStorage` tests: it refuses a relative root, a root inside the web or content root, and a path that escapes the root; save then read returns the same bytes.
- [x] T066 [P] [US1] `PersistenceTests` on LocalDB with the real migrations: the checks reject `size_bytes = 0` and inconsistent soft-delete rows; `storage_path` is unique; `uploaded_by_user_id` accepts NULL.
- [x] T067 [P] Constant tests: `AttachmentsController.MaxRequestBytes > AttachmentOptions.MaxSizeBytes`, and `PlatformAuth.SessionScheme == SessionAuthentication.Scheme`. The test project may reference both Presentations.
- [x] T068 Run `dotnet build` and `dotnet test Ilmi.sln`. The architecture tests pass without being edited, and the Support files are unchanged (`git diff --stat src/Modules/Support` is empty). (§2.3, §8.10, SC-003)

## Phase 7: Docs

- [x] T070 [P] Update `docs/Database-Documentation.md` for `platform.attachments`. (§9 "A new entity" step 4)
- [x] T071 [P] Update the Platform `README.md`: the table, the endpoints, `IAttachmentDirectory`, and "Development stores files locally; other environments answer 503 until F001". (§8.8)
- [x] T072 [P] Update `Development-Guidelines.md`:
  - §1 module table: Platform is no longer "persistence only"; it exposes `ICountryDirectory` and `IAttachmentDirectory` and has an API;
  - §8.9: the new test project.

  The D1/D2 note is already in §7.2 (T003).

  (MR10)
- [x] T073 [P] Correct the design documents: the constraint-name case (`ck_`), and the stale point A11 in `db-final-design.md` (Platform's migrations exist). (MR10)
- [x] T074 Set spec.md **Status: Implemented** and tick SC-001 to SC-004.

## Implementation notes (2026-12-03)

Places where the code differs slightly from the task text, and why:
- **T010:** `StoragePath` is built with `CultureInfo.InvariantCulture`. With a culture like `ar-SA`, `{now:yyyy}` gave a Hijri year. It is always a RELATIVE key; a domain test covers it.
- **T031/T038:** `AttachmentOptions` is registered and checked at start-up (`ValidateOnStart` + `AttachmentOptionsValidator`) by `AddPlatformPresentation`, not by `AddPlatformApplication`. The reasons: the check compares it with `AttachmentsController.MaxRequestBytes`, and Platform.Application has no options package. A host without the Presentation (the flow tests) registers an instance itself.
- **T038:** `Platform.Application` now references `FluentValidation.DependencyInjectionExtensions` 12.2.0, the same package and version as `Users.Application`. It is needed for `IServiceCollection` and validator scanning. No package is new to the solution.
- **T051:** added `RejectLargerRequestsAttribute`. MVC reports a form that fails to read, including Kestrel's own 413, as 400, so the filter answers **413 `request.too_large`** from `Content-Length` before reading. It runs after authentication (401 first).
- **T053/T054:** in Development, the root comes from `Attachments:LocalStorage:RootPath` (set it with user-secrets). Without a setting it falls back to `%TEMP%/Ilmi/attachments`. No machine-specific path is committed in `appsettings.Development.json`.
- **T063:** the HTTP tests sign in through the real Users & Identity register + login flow, with fakes only for the email sender and the country catalogue (not seeded).
- **T068:** `dotnet test Ilmi.sln`: 225 passed (Platform 43, Users & Identity 123, architecture 58, integration 1). `has-pending-model-changes`: none. The stale ignored folder `src/Modules/UsersIdentity` (bin/obj only) was deleted, so `Modules_AreExactlyTheSixApprovedOnes` passes.

## Dependencies

- Phase 0 blocks everything.
- Domain → Contracts → Application → Infrastructure → Presentation → Host.
- T040 blocks T045, and T042-T044 block T053.
- T060 blocks T061-T067.
- Docs go last.
- Within a phase, `[P]` tasks run in parallel.

---

## Future tasks (not part of this feature)

- [ ] **F001** Production storage adapter. Choose the object storage, add its adapter in `Platform.Infrastructure/ExternalServices/`, and register it outside Development in place of `UnconfiguredFileStorage`. Secrets come from configuration (§6.6, §8.7). It needs its own spec folder.
- [ ] **F002** Clean-up job (design A9). Remove the stored files of soft-deleted attachments, and of files stored without a row (failed uploads). When linking exists, also remove files that were never linked. It needs `IFileStorage.DeleteAsync` and its own spec folder.
