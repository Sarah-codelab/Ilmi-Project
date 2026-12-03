# Feature Specification: General Attachments

**Feature:** `001-attachments`
**Created:** 2026-12-03
**Status:** Implemented (2026-12-03). The migration `AddAttachments` is generated; applying it is a manual step.
<!-- Status: Draft | Approved | Implemented (Development-Guidelines §12) -->
**Input:** the approved Attachments plan, revision 3 of the database design ([db-final-design.md](../../docs/db-final/db-final-design.md) section 4 and section 14).
**Next documents:** [plan.md](plan.md) (how), [tasks.md](tasks.md) (steps).

> **بالمصري:** الملف ده بيقول **إيه** اللي عايزين نعمله و**ليه**، من غير تفاصيل تقنية. الـ feature دي عن **الفايلات بس**: المستخدم المسجّل يرفع فايل. وأي مستخدم مسجّل يقدر يشوف بيانات أي فايل وينزّله. بس صاحب الفايل لوحده هو اللي يقدر يمسحه (soft delete). ربط الفايلات بالتذاكر **برّه** الـ feature دي، وهيتكتب له spec لوحده بعدين. والضيوف مش هيقدروا يرفعوا دلوقتي.

---

## 1. Why

- Several features will need files. Contact Us is the first one, and others will come later.
- If each feature keeps its own copy of "file name, type, size, location, uploader", the same rules get written many times, and they can drift apart.
- One shared file catalogue gives one place for file rules: safe names, hashes, soft delete and clean-up. Features will link to it later through their own link tables.

## 2. Goals

1. A signed-in user can upload a file and get back a reference to it.
2. Any signed-in user can read a file's details and download it. Only the uploader can delete it.
3. Other modules can check, through a published contract, that a file exists and is not deleted, and can soft-delete it. This prepares for linking later.
4. Uploads are limited to 3 MB and to the types jpg, jpeg, png, pdf, pptx, doc and docx.
5. A deleted file can no longer be read, downloaded or used.

## 3. Scope

**In scope**
- Upload, get details, download and soft delete, for signed-in users.
- The shared file catalogue table and its single database change.
- The contract other modules will use to check and delete files.
- File storage: a local folder in Development only. Every other environment answers "storage not configured".
- Automated tests for all of the above.

**Out of scope**
- **Linking attachments to tickets, to be specified separately later.** This feature does not change the ticket tables or the Support module in any way.
- **Guest uploads.** Uploading needs a signed-in user for now. The "uploaded by" field stays **optional** in the table, so guest uploads (for example for Contact Us) can be added later without a schema change.
- Fine-grained read permissions. Who may read a file will be decided by the module that links it to an entity (section 8).
- The production storage adapter (future task F001).
- Removing deleted or never-used files from storage (future task F002).
- Virus scanning, image resizing, previews and rate limiting.

## 4. User stories

### US1: Upload a file (priority P1)
As a **signed-in user**, I want to upload a file and get a reference back, so that I can use it later.

**Independent test:** sign in, upload one valid file, and get a reference with the file's details.

**Acceptance criteria**
1. **Given** I am signed in and send a valid file, **when** I upload it, **then** I get a reference, the original name, the size and the type, and the file is recorded as uploaded by me.
2. **Given** I am not signed in, **when** I upload, **then** I am refused as unauthenticated and nothing is stored.
3. **Given** an empty file, **then** it is rejected with a clear validation message.
4. **Given** a file larger than 3 MB, or of a type outside jpg, jpeg, png, pdf, pptx, doc or docx, **then** it is rejected and nothing is stored.
5. **Given** a request far larger than the limit, **then** it is refused before the file is read.
6. The stored name never comes from the file name I sent. Two uploads called `cv.pdf` never overwrite each other.
7. **Given** storage is not configured in this environment, **then** I get a clear "not configured" answer and nothing is recorded.

### US2: See a file's details and download it (priority P1)
As **a signed-in user**, I want to see a file's details and download it, so that I can view files that are shared with me (for now, any file).

**Acceptance criteria**
1. **Given** any existing file, uploaded by me or by another user, **when** I ask for its details, **then** I get the name, type, size and upload time.
2. **Given** any existing file, **when** I download it, **then** I receive the same bytes, with the type recorded at upload and the original name. The browser is told to save it, never to open it inline.
3. **Given** a file that does not exist or is deleted, **then** I get "not found".
4. **Given** I am not signed in, **then** I am refused as unauthenticated.

### US3: Delete a file (priority P2)
As **the uploader**, I want to delete my file, so that it can no longer be used.

**Acceptance criteria**
1. **Given** my own file, **when** I delete it, **then** it is marked deleted with the time and with me as the actor. Its record stays.
2. **Given** a deleted file, **then** its details and download answer "not found" for everyone.
3. **Given** a file uploaded by **another** user, **when** I try to delete it, **then** I get "not found", the same answer as for a missing file, and the file is unchanged.
4. **Given** a file that does not exist or is already deleted, **then** I get "not found".
5. **Given** I am not signed in, **then** I am refused as unauthenticated.

### US4: Other modules can check and delete files (priority P2)
As **another module** (later, ticket linking), I want to check a file and soft-delete it through a published contract, so that I never link a missing or deleted file.

**Acceptance criteria**
1. **Given** an existing file, **then** the check returns its details. **Given** a missing or deleted file, **then** it returns nothing.
2. **Given** several references, **then** one call returns the details of those that exist and are not deleted.
3. Deleting through the contract records the time and the actor (or the system). Repeating it is harmless.

## 5. Requirements

### Functional
- **FR-001:** For each uploaded file, the system MUST record: the original name, a generated stored name, the extension, the type, the size, the storage location, a content hash, the uploader, and the upload time.
- **FR-002:** The uploader field MUST be optional in storage (nullable), even though uploads require a signed-in user for now.
- **FR-003:** Upload, details, download and delete MUST require a signed-in user.
- **FR-004:** The system MUST reject, at upload time, empty files and files outside the general limit (at most 3 MB; jpg, jpeg, png, pdf, pptx, doc, docx). The limit MUST be configurable.
- **FR-005:** A future module's own limits MAY be stricter than the general limit and MUST NOT be wider.
- **FR-006:** Any signed-in user can read the details of, and download, any file that exists and is not deleted. Only the uploader can delete a file. A delete by anyone else, and any request for a missing or deleted file, answers the same "not found".
- **FR-007:** Deleting MUST be a soft delete that records the time and the actor.
- **FR-008:** Uploaded files MUST NOT be reachable as public static files.
- **FR-009:** Expected failures MUST return clear, stable error codes, never a server error.
- **FR-010:** The type sent to the client on download MUST come from the server's own records, not from the uploading client.
- **FR-011:** Downloads MUST always be offered as a file to save (never shown inline), and MUST tell the browser not to guess the type.

### Key entity (business view)
- **Attachment:** one uploaded file and its details, shared by all features.

## 6. Clarifications

All questions are answered. The answers below are recorded on 2026-12-03.

| # | Question | Answer |
|---|---|---|
| C1 | How is the file sent? | **Form upload (multipart).** This is an approved deviation from the "command is the JSON body" rule. |
| D2 | What does the download return? | **The file bytes.** This is an approved exception to "success returns a JSON DTO". Errors stay in the standard error format. |
| — | Who can read and who can delete? | **Read and download:** any signed-in user. **Delete:** the uploader only; anyone else gets "not found". |
| C3 | General upload limit | **3 MB; jpg, jpeg, png, pdf, pptx, doc, docx.** Module limits may only be stricter. The request limit is 3.5 MiB to allow for the form overhead. |
| C5 | Storage | **Development:** a local folder from configuration, outside the public web root. **Elsewhere:** "not configured" (503). Production storage is future task F001. |
| — | Guests | **Not allowed to upload for now.** The uploader field stays optional for later. |
| — | Ticket linking (C2, C4, C6) | **Out of scope** for this feature. To be specified separately later. |

## 7. Success criteria

- [x] **SC-001:** Every acceptance criterion in section 4 is covered by an automated test that passes. (`Ilmi.Modules.Platform.Tests`: 43 tests.)
- [x] **SC-002:** No cross-schema foreign key exists, and the architecture tests stay green. (58/58.)
- [x] **SC-003:** The Support module and `support.ticket_attachments` are unchanged. (`git diff --stat src/Modules/Support` is empty.)
- [x] **SC-004:** No expected failure returns HTTP 500. (Expected failures are 400, 401, 404, 413 or 503, each covered by a test.)

## 8. Known risks (accepted, not blockers)

| Risk | Why it is accepted now | Where it gets solved |
|---|---|---|
| **Reads are open to any signed-in user.** Whoever knows an attachment's id can read and download it. | Several users will need to view attachments later, and Phase 1 has no roles. | **Real read authorization will be defined by the consuming module** when attachments are linked to an entity (for example "only staff and the ticket's owner"). `IAttachmentDirectory` is an **existence check only**; it does not authorize anyone. |
| **Ids are sequential GUIDs**, so they reveal creation order and approximate creation time. | The first 8 bytes still come from `Guid.NewGuid()`, which leaves about 60 random bits. That is far too many to enumerate. Sequential ids keep SQL Server inserts fast (§3.2). | The id strategy is **not changed**. If a later spec exposes ids publicly (for example in public links), that spec can revisit it. |

> **بالمصري:** كل الأسئلة اتجاوبت: الرفع multipart، والتنزيل بيرجّع bytes الفايل كاستثناء متوافق عليه، والحد 3 ميجا والـ 7 امتدادات، والتخزين فولدر محلي في الـ Development بس. لازم المستخدم يكون مسجّل دخول، والضيوف لأ دلوقتي، بس عمود `uploaded_by_user_id` هيفضل nullable عشان نضيفهم بعدين. أي مستخدم مسجّل يقدر يقرا وينزّل أي فايل. المسح لصاحب الفايل بس، وأي حد تاني بياخد "not found". وفي القسم 8 المخاطر اللي قبلناها: القراءة مفتوحة لأي حد مسجّل لحد ما الموديول اللي هيربط الفايلات يحدد مين يقرا. والـ ids متسلسلة بس مش سهل تخمينها، لإن فيها حوالي 60 bit عشوائية.
