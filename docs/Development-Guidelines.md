# Ilmi Development Guidelines

The permanent development reference for the Ilmi backend. Read it **before every task**.

## How to read this document

This document contains only guidelines that are backed by the code:

| Tag | Meaning |
|---|---|
| **[Established]** | Found in the existing code, and in most cases enforced by a test or applied consistently. Follow it exactly. |

The code is the source of truth. If this document and the code disagree, the code wins and this document must be corrected (rule 10 of the [Mandatory Rules](#mandatory-rules-for-future-development)).

Project status: **Users & Identity** is implemented end to end (domain, application, persistence, API, tests). **Platform** has persistence plus one end-to-end feature, general attachments ([specs/001-attachments](../specs/001-attachments/spec.md)). **Family, Notifications, Support and Cms** have a Domain, a DbContext, configurations and an initial migration. Their Application and Presentation projects are empty skeletons. For everything above the persistence layer, Users & Identity is the reference implementation.

---

## Mandatory Rules for Future Development

> **These ten rules apply to every task, with no exceptions.**

1. **Before starting any new task, read `docs/Development-Guidelines.md`.**
2. **Inspect the relevant existing modules and implementations before writing code.** For a new use case, read the Users & Identity use cases. For a new table, read the existing configurations.
3. **Follow the established naming conventions used by the existing Domain Entities** ([section 3](#3-naming-conventions)).
4. **Follow Modular Monolith + Clean Architecture** ([section 2](#2-architecture-standards)).
5. **Respect module boundaries and layer dependencies.** `tests/Ilmi.ArchitectureTests` fails the build when a project reference breaks a rule.
6. **Do not introduce new architectural patterns or conventions without a clear reason and explicit approval.** This covers MediatR, a generic repository, AutoMapper, domain-event infrastructure, a response envelope and API versioning. None of them exists today.
7. **Reuse existing abstractions and shared components whenever appropriate** (`Result`, `Error`, `ICommandHandler`, `IUnitOfWork`, `IAuditable`, `SequentialGuid`, `SqlChecks`, `ApiResults`).
8. **Do not modify unrelated modules or files.**
9. **Do not introduce unnecessary dependencies or packages.** Pin any approved package to the .NET 10 line (see [section 6.8](#68-packages-and-versions)).
10. **Update this document whenever an approved architectural or coding-standard change is introduced.**

Also, until a task explicitly says otherwise: **never rename, move or restructure existing entities, files or migrations as a side effect of another task.**

---

## 1. Solution at a glance

**Technology:** .NET 10 (`net10.0`), ASP.NET Core, EF Core 10 with SQL Server, FluentValidation 12, Swashbuckle, xUnit. `Nullable` and `ImplicitUsings` are enabled in every project.

**Style:** a Modular Monolith. One deployable API (`Ilmi.Api`) and one worker (`Ilmi.Worker`), split into six business modules. Each module uses Clean Architecture internally.

```text
Ilmi.sln
src/
  Host/
    Ilmi.Api/                  composition root (Program.cs); no business code
    Ilmi.Worker/               background-job host (empty Generic Host today)
  BuildingBlocks/
    Ilmi.SharedKernel/         Result/Error, ICommand/IQuery/handlers, IAuditable, IAppendOnly, SequentialGuid
  Modules/
    Users/        (projects are named Ilmi.Modules.UsersIdentity.*)
    Family/  Notifications/  Platform/  Support/  Cms/
      Ilmi.Modules.<Module>.Contracts        public surface for other modules
      Ilmi.Modules.<Module>.Domain
      Ilmi.Modules.<Module>.Application
      Ilmi.Modules.<Module>.Infrastructure
      Ilmi.Modules.<Module>.Presentation
      README.md
tests/
  Ilmi.ArchitectureTests/      enforces the dependency rules and the approved module list
  Ilmi.IntegrationTests/       host smoke test
  Ilmi.Modules.UsersIdentity.Tests/   domain, flow, HTTP-flow and persistence tests
docs/
```

| Module | Schema | Status |
|---|---|---|
| Users & Identity | `users` | Implemented |
| Platform | `platform` | Persistence + attachments API (`api/attachments`). Exposes `ICountryDirectory` and `IAttachmentDirectory` |
| Family | `family` | Persistence only |
| Notifications | `notifications` | Persistence only |
| Support | `support` | Persistence only |
| Cms | `cms` | Persistence only |

Empty folders carry a `.gitkeep`. Delete it when you add the first real file in that folder. **[Established]**

---

## 2. Architecture standards

### 2.1 Module isolation and boundaries **[Established]**

- The six modules are fixed. `Modules_AreExactlyTheSixApprovedOnes` fails if a module folder is added or removed. The retired modules `Users`, `Identity` and `Settings` must not return as separate projects.
- A module owns its schema, its DbContext and its data.
- A module uses another module **only through that module's `Contracts` project**.
- **No cross-schema foreign keys and no cross-module navigation properties.** Cross-module references are plain ids (`Guid UserId`, `short MobileCountryId`) and are checked through a Contracts interface. Physical foreign keys exist only inside one module.
  - Example: `FamilyLink.GuardianUserId` is a plain `Guid`. Its XML doc says "Logical references to users.users.id (no foreign keys across modules)."
  - Example: Users & Identity checks `MobileCountryId` through `Platform.Contracts.ICountryDirectory`.
- Nothing references a Host project.
- A module's `Presentation` and `Infrastructure` are used only by the Host.

### 2.2 Module internal structure **[Established]**

Every module has exactly five layer projects: `Contracts`, `Domain`, `Application`, `Infrastructure`, `Presentation`. Do not add a sixth. The `Module_HasAllFiveLayerProjects` test requires all five.

### 2.3 Layer dependency direction **[Established]**

The rules are enforced by `ModuleArchitectureTests` against the `.csproj` files:

| Project | May reference |
|---|---|
| Contracts | nothing |
| Domain | `Ilmi.SharedKernel` only |
| Application | own Domain, own Contracts, SharedKernel, **other modules' Contracts** |
| Infrastructure | own Application / Domain / Contracts, SharedKernel, other modules' Contracts |
| Presentation | own Application, own Contracts, SharedKernel, other modules' Contracts. **Never Domain or Infrastructure.** |
| SharedKernel | nothing |
| Host | any module's Presentation, Application and Infrastructure |

```text
Presentation ─► Application ─► Domain ─► SharedKernel
Infrastructure ─► Application          Application ─► own Contracts
```

A new `ProjectReference` that breaks the table breaks the build. Do not edit the architecture tests to make a violation pass.

**ASP.NET Core Identity is isolated** (`IdentityIsolationTests`). The Domain `User` is a plain class. `ApplicationUser : IdentityUser<Guid>`, `UserManager` and the Identity DbContext live only in Infrastructure. Use cases reach Identity through the `IUserAccountManager` port. No Identity package or type may appear in Contracts, Domain, Application or Presentation.

### 2.4 Communication between modules

- **Established:** synchronous calls through a Contracts interface. The Contracts interface is declared in `Contracts/Services/I<Name>.cs`, and its implementation is **registered by the owning module**.
  - `IUserDirectory`, `IUserRuleService` and `IAddDependentLockout` are implemented in Users' **Application** (`Services/ContractServices.cs`).
  - `ICountryDirectory` is implemented in Platform's **Infrastructure** (`Repositories/CountryDirectory.cs`).
  - `IAttachmentDirectory` is implemented in Platform's **Application** (`Services/AttachmentDirectory.cs`). It is an existence check; read authorization belongs to the module that links the attachment.
- **Established:** Contracts expose DTOs and enums, **never entities**. Values are enum names as strings (for example `UserSummaryDto.UserType` is `"External"`).

### 2.5 Shared Kernel / Building Blocks **[Established]**

`Ilmi.SharedKernel` is deliberately tiny. It contains:

| Type | Purpose |
|---|---|
| `Domain/Result.cs`: `Result`, `Result<T>`, `Error`, `ErrorType` | success/failure without exceptions |
| `Application/Messaging.cs`: `ICommand<T>`, `IQuery<T>`, `ICommandHandler<,>`, `IQueryHandler<,>`, `Unit` | use-case contracts |
| `Domain/Auditing.cs`: `IAuditable`, `IAppendOnly` | audit columns and append-only markers |
| `Domain/SequentialGuid.cs` | sequential GUIDs for SQL Server |

Rules:
- Add to SharedKernel only what **every** module needs and what is not specific to a module. When unsure, keep it in the module.
- Domain-layer SharedKernel types are in `Ilmi.SharedKernel.Domain`. Application-layer types are in `Ilmi.SharedKernel.Application`.
- Never add a package to SharedKernel. It references nothing today (tested by `SharedKernel_ReferencesNothing`).

### 2.6 Dependency injection and module registration **[Established]**

Each layer project that needs registrations has **one `DependencyInjection` static class at the project root**, in the layer's root namespace, with **one extension method named `Add<Module><Layer>`**:

| Layer | Method | Example |
|---|---|---|
| Application | `AddUsersIdentityApplication(this IServiceCollection, IdentitySecurityOptions?)` | handlers, validators, services, Contracts implementations |
| Infrastructure | `AddUsersIdentityInfrastructure(...)`, `AddFamilyInfrastructure(string connectionString)`, ... | DbContext, interceptor, repositories, adapters |
| Presentation | `AddUsersIdentityPresentation()` | controllers, authentication, exception handler |

- The Host (`Ilmi.Api/Program.cs`) calls them. A module never registers another module's services.
- The connection string and secrets are passed **in** from the host configuration. Nothing is hardcoded. Each module may have its own connection string (`ConnectionStrings:<Module>`) and falls back to `ConnectionStrings:UsersIdentity`.
- **Handlers are registered by assembly scanning** in the Application `DependencyInjection` (every non-abstract class implementing `ICommandHandler<,>` or `IQueryHandler<,>`, as scoped). **Validators** are registered with `AddValidatorsFromAssembly`. Do not register handlers or validators by hand.
- Lifetimes: handlers, services, repositories and the DbContext are **scoped**. Crypto and token services are **singleton**. `TimeProvider.System` is registered with `TryAddSingleton`.
- `Add<Module>Infrastructure` calls `TryAddSingleton(TimeProvider.System)` so it can be used alone.
- Ports that are not configured yet use `TryAdd...` with an `Unconfigured...` implementation that throws `ExternalIntegrationException` (HTTP 503). A later module overrides them. Never fake a success.
- Migrations are **never applied automatically** at startup.

---

## 3. Naming conventions

The existing Domain Entities are the source of truth. Mirror them.

### 3.1 Project, folder, file and namespace naming

| Item | Convention | Evidence |
|---|---|---|
| Solution prefix | `Ilmi.` | `Ilmi.sln` |
| Project | `Ilmi.Modules.<Module>.<Layer>` | `Ilmi.Modules.Family.Domain` |
| Module name in code | PascalCase, singular concept. For Users & Identity it is **`UsersIdentity`** in every project and namespace. Only the folder is `Modules/Users/`. | `Ilmi.Modules.UsersIdentity.Domain` |
| Namespace | the project name plus, **only in some layers**, a sub-namespace (below) | |
| Namespace style | file-scoped (`namespace X;`) | everywhere |
| Domain entity namespace | `Ilmi.Modules.<Module>.Domain.Entities`, **regardless of subfolder** (`Entities/Users/User.cs` and `Entities/Identity/Otp.cs` are both in `...Domain.Entities`) | `User.cs`, `Otp.cs` |
| Domain enum namespace | `...Domain.Enums`. Value objects: `...Domain.ValueObjects`. Rule codes: `...Domain.Rules` | |
| Application namespaces | `...Application.Abstractions`, `.Commands.<Area>`, `.Queries.<Area>`, `.Dtos`, `.Common`, `.Services` | `Application.Commands.Identity` |
| Infrastructure namespaces | `...Infrastructure.Persistence` (this also holds `UnitOfWork` and the repositories, although the files are in `Persistence/Repositories/`), `...Persistence.Configurations`, `...Persistence.Identity`, `...Infrastructure.ExternalServices` | |
| Presentation namespaces | `...Presentation` and `...Presentation.Controllers` (also for the `Controllers/Identity` and `Controllers/Users` subfolders) | |
| Files | PascalCase. A file is named after its main type, **or after a group** when it holds several closely related types (`Ports.cs`, `Lookups.cs`, `Enums.cs`, `SupportEntities.cs`, `LoginCommands.cs`) | |

Subfolders group files but do **not** change the namespace in Domain and Presentation. Follow the existing pattern of the layer you are in.

### 3.2 Domain entities **[Established]**

**Entity and class naming**
- Singular PascalCase noun: `User`, `ExternalUser`, `FamilyLink`, `SupportTicket`, `NotificationDelivery`, `UserRuleAssignment`.
- All entities are `public sealed class`.
- The table is the snake_case plural, given in the class's XML summary: `/// <summary>family.family_links: ...</summary>`.
- Lookup/reference entities use the same style and have a **public constructor taking all values** (`DisabilityType`, `Rule`, `TicketType`) because they are seeded.

**Shape of an entity**
```csharp
public sealed class FamilyLink : IAuditable
{
    private FamilyLink() { }                         // for EF Core

    public static FamilyLink Create(Guid guardianUserId, Guid dependentUserId, LinkMethod method, DateTime now, Guid? createdBy = null) => new()
    {
        Id = SequentialGuid.Create(), GuardianUserId = guardianUserId, ...
    };

    public Guid Id { get; private set; }
    public LinkStatus Status { get; private set; }
    public DateTime? UnlinkedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public Result Unlink(UnlinkReason reason, Guid unlinkedBy, DateTime now) { ... }
}
```
- A **private parameterless constructor** for EF Core. **Every property has a `private set`** (or `protected set` on `CacheEntity`). State changes go through methods.
- `IAuditable` properties (`CreatedAt`, `CreatedBy`, `UpdatedOn`, `UpdatedBy`) are the **only** public setters, because the interceptor writes them.
- Non-nullable `string` properties default to `""`. Optional values use `?`.
- `byte[] RowVersion { get; private set; } = [];` for optimistic concurrency, where the table has `row_version`.
- **How an entity is created** (follow the closest existing example):
  - Entity with rules to enforce: **`public static Result<T> Create...(...)`** (`User.CreateExternal`, `User.CreateInternal`).
  - Entity that is always valid or has no rules: **`public static T Create(...)`** (`FamilyLink.Create`, `OtpChallenge.Issue`) or a **public constructor** (`Notification`, `SystemSetting`, `SupportTicket`, the Cms entities).
  - Creation methods take the time as a **`DateTime now` parameter**. Domain code never calls `DateTime.UtcNow`.
  - Ids are created in the domain with `SequentialGuid.Create()` (never `Guid.NewGuid()` or `Guid.CreateVersion7()` for SQL Server keys).
- Behaviour methods return `Result` / `Result<T>` when they can fail, and `void` when they cannot (`Notification.MarkRead`, `Delete`).

**Properties**
- PascalCase. Booleans start with `Is`/`Has`/`Can` (`IsActive`, `IsRead`, `CanSignIn`).
- Timestamps end in `At` (`CreatedAt`, `ExpiresAt`, `RevokedAt`, `LinkedAt`) and are nullable when optional (`DateTime? ConsumedAt`). **The exception is `UpdatedOn`**, the audit property, which maps to the column `updated_at`.
- Bytes: `byte[]`. Hashes and ciphertext are `byte[]` (`CodeHash`, `RefreshTokenHash`, `PendingPayload`).
- Money, dates: `DateOnly` for dates without time (`DateOfBirth`), `DateTime` (always UTC) for instants.

**Primary and foreign keys**
- Primary key: **`Id`**. Composite or natural keys use their meaningful name: `UserId` (a profile or one-to-one table keyed by the user), `SettingKey`, `Code` (`TicketStatus`, `NotificationTemplate`), `(Scope, ScopeKey)`.
- Key type by purpose:
  - `Guid` (sequential): business aggregates and anything created by the domain.
  - `short`: seeded lookup tables (`Avatar`, `DisabilityType`, `Rule`, `TicketType`, `CountryCallingCode`).
  - `long` (database identity): append-only/high-volume logs (`LoginAudit`, `UserRuleHistory`, `Notification`, `NotificationDelivery`).
- Foreign key property: **`<Referenced>Id`** (`TicketTypeId`, `DisabilityTypeId`, `AvatarId`, `RuleId`, `NotificationId`). With a role: `GuardianUserId`, `DependentUserId`, `InitiatedByUserId`, `TermsAcceptedByUserId`, `UnlinkedByUserId`. Where an FK is a code, it is `TemplateCode`, `StatusCode`.
- Audit users: `CreatedBy`/`UpdatedBy` in C# map to the columns `created_by_user_id`/`updated_by_user_id` (also `AssignedBy` to `assigned_by_user_id`, `ChangedBy` to `changed_by_user_id`).

**Navigation properties**
- **Reference navigation:** nullable, `private set`, named after the entity: `public ExternalUser? ExternalUser { get; private set; }`, `Settings`, `CurrentRule`.
- **Collection navigation:** exposed as `IReadOnlyCollection<T>`, **backed by a private `List<T>` field** named `_camelCase`, initialised with `[]`:
  ```csharp
  private readonly List<UserRuleHistory> _ruleHistory = [];
  public IReadOnlyCollection<UserRuleHistory> RuleHistory => _ruleHistory;
  ```
  EF Core reaches the field through `UsePropertyAccessMode(PropertyAccessMode.Field)`.
- Read-only **computed views** over related entities are marked in the configuration with `b.Ignore(...)` (`User.DateOfBirth`, `LifeStage`, `QrCode`, `MobileE164`, `CanSignIn`).
- Navigations exist only **inside a module**. Cross-module links are plain id properties.
- Translations are separate entities keyed `(<Parent>Id, Locale)` (`ExhibitionTranslation`).

**Enums** (`Domain/Enums/Enums.cs`, one file per module, or one file per enum when there is only one: `SettingValueType.cs`)
- Singular PascalCase type names, **PascalCase members**, one-line declarations: `public enum LinkStatus { Active, Unlinked }`.
- Named for the concept, with no `Enum` suffix. Use a `<Concept>Type`, `<Concept>Status`, `<Concept>Method` or `<Concept>Reason` suffix where it reads naturally (`UserType`, `AccountStatus`, `LinkMethod`, `UnlinkReason`).
- An XML summary states the meaning where it is not obvious.
- **Enums are stored as strings**, not numbers (`HasConversion<string>()`), with a `CHECK` constraint. The enum member name is the database value. Renaming a member is therefore a data migration.
- Mixed case is allowed where it is the real term: `DevicePlatform { iOS, Android }`.
- Language and locale are stored as lowercase codes `ar`/`en` through a converter. In C# they are `Language { Ar, En }` and `Locale { Ar, En }`.

**Interfaces**
- `I` prefix, PascalCase. Role names for ports: `IUserRepository`, `IUnitOfWork`, `ICurrentUser`, `ISessionRepository`, `IOtpCodeService`, `ITokenService`, `IPayloadProtector`, `IIdentityEmailSender`, `IUserAccountManager`, `IExternalIdentityVerifier`.
- Contracts: `I<Capability>` with a role-style name: `IUserDirectory`, `ICountryDirectory`, `IUserRuleService`, `IAddDependentLockout`.

**Classes and methods**
- Methods: PascalCase verbs. Async methods end in **`Async`** and take **`CancellationToken ct`** as the last parameter (spelled `ct`).
- Domain methods are verbs describing the business action: `Rename`, `Deactivate`, `AssignRule`, `ReplaceRule`, `ActivatePendingAccount`, `RegisterFailedAttempt`, `Consume`, `Reissue`, `Unlink`, `MarkRead`.
- Boolean query methods: `Is...`, `Has...`, `Can...` (`IsExpired(now)`, `HasRule(id)`, `CanResend(max)`).
- Private fields: `_camelCase`. Constants: PascalCase (`QrCode.Length`).
- `///` XML summaries explain *business meaning and reasons* (table, SRS reference, why), not the obvious.

**Code values**
- Error codes: lowercase snake_case with a dot-separated area: `user.first_name_required`, `auth.invalid_credentials`, `otp.invalid_or_expired`, `registration.email_taken`.- Rule codes, status values and similar seed codes: PascalCase, same as the C# names (`RuleCodes.RegistrationOfficer = "RegistrationOfficer"`).

---

## 4. Domain layer rules

### 4.1 Independence **[Established]**
- The Domain references only SharedKernel. It uses no EF Core, ASP.NET, Identity, FluentValidation or other framework types. `Domain_ReferencesOnlySharedKernel` and `IdentityIsolationTests` enforce this.
- Domain code does not read the clock, configuration, the current user or the database. Everything it needs is **passed in** (`DateTime now`, `DateOnly today`, `Guid? createdBy`).
- Persistence settings (column names, lengths, indexes, `HasData`) live in Infrastructure configurations. **They are never attributes on entities.**

### 4.2 Entity responsibilities **[Established]**
- An entity **protects its own invariants** and exposes behaviour methods. Business rules and validation of a single entity live in the entity (see `User.CreateExternal`, `User.Rename`, `OtpChallenge.Consume`).
- Rules that need data from outside (uniqueness, another module, configuration) belong in the Application layer (`RegistrationChecks`, handlers).
- Entities do not call repositories, other modules or services.

### 4.3 Aggregates and relationships
- **[Established]** `User` is the aggregate root of an account. It owns `ExternalUser` or `InternalUser`, `Settings`, `CurrentRule` and `RuleHistory`, and it changes them through its own methods (`ReplaceAccessibilityNeeds`, `AssignRule`, `ReplaceRule`). Callers do not modify the children directly.
- **[Established]** Standalone entities (`FamilyLink`, `SupportTicket`, `Notification`, `OtpChallenge`, `UserSession`) are their own roots.
- **[Established]** An aggregate refers to other aggregates and to other modules **by id**.

### 4.4 Value objects **[Established]**
- Value objects live in `Domain/ValueObjects`. Today they are **static helper classes**, not record types: `EmailAddress` (`IsValid`, `Normalize`), `QrCode` (`Generate`, `IsValid`), `AgeBands` (`Classify`). Properties are stored as primitives (`string Email`, `string QrCode`).
- Follow this pattern. Do not convert them to records or change how entities store them.

### 4.5 Domain enums **[Established]**
See [section 3.2](#32-domain-entities-established).

### 4.6 Domain errors and business rules **[Established]**
- Domain failures are returned as `Result`/`Result<T>` carrying an `Error`. **They are not thrown as exceptions.**
- A module's domain failures are static `Error` fields in a static class at the Domain root (`UserErrors`):
  ```csharp
  public static readonly Error FirstNameRequired = Error.Validation("user.first_name_required", "First name is required (max 250 characters).");
  ```
- Use the factory method that matches the situation: `Error.Validation`, `NotFound`, `Conflict`, `Unauthorized`, `Forbidden`, `Locked`, `Failure`.
- Business thresholds are not hardcoded in the Domain. They come from configuration/options and are passed in (`TimeSpan? pendingActivationWindow`, `int? threshold`).
- Where the business has not decided a value, the code says so and behaves safely. Example: `AddDependentMaxFailedAttempts` is `null`, and failures are counted but never lock. Keep such open decisions visible in the XML docs.
- Seed and stable ids are constants in a static class (`RuleCodes`, `RuleIds`).

---

## 5. Application layer rules

### 5.1 Use-case organisation **[Established]**

```text
Application/
  Abstractions/Ports.cs          interfaces the Application needs (repositories, IUnitOfWork, ICurrentUser, crypto, email)
  Commands/<Area>/*.cs           e.g. Commands/Identity/LoginCommands.cs, Commands/Users/UserCommands.cs
  Queries/<Area>/*.cs            e.g. Queries/Users/UserQueries.cs
  Dtos/Dtos.cs                   response DTOs and the Mapping extensions
  Common/                        shared use-case helpers (OtpService, IdentityErrors, RegistrationSupport)
  Services/                       Contracts implementations, SessionAuthenticator
  IdentitySecurityOptions.cs     options classes
  DependencyInjection.cs
```
- `<Area>` groups use cases (`Identity`, `Users`). Files group related use cases of one flow (`LoginCommands.cs`, `PasswordCommands.cs`).

### 5.2 Commands, queries and handlers **[Established]**
- **No MediatR.** The SharedKernel interfaces are the mechanism:
  ```csharp
  public interface ICommandHandler<in TCommand, TResponse> where TCommand : ICommand<TResponse>
  { Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken ct); }
  ```
  Controllers inject the handler interface directly.
- **A command or query is a `sealed record`** implementing `ICommand<TResponse>` or `IQuery<TResponse>`. Use `Unit` when there is nothing to return.
  ```csharp
  public sealed record LoginWithPasswordCommand(string Email, string Password, ClientType ClientType = ClientType.Web) : ICommand<OtpRequestedDto>;
  public sealed record GetMyProfileQuery : IQuery<UserProfileDto>;
  ```
- **The command record is also the HTTP request body** (see [section 7](#7-api--presentation-layer-rules)). Parameters are primitive or enum types, never entities.
- **Naming:** commands are `<Verb><Noun>Command` (`LoginWithPasswordCommand`, `VerifyLoginOtpCommand`, `ReplaceMyAccessibilityNeedsCommand`). Queries are `Get<Noun>Query` (`GetMyProfileQuery`). The handler is `<CommandName without suffix>Handler` (`LoginWithPasswordHandler`). The validator is `<CommandName without suffix>Validator`.
- **A command, its validator and its handler live together in one file**, in this order.
- Handlers are `public sealed class` with a **primary constructor** that takes dependencies, and one method `HandleAsync(<param>, CancellationToken ct)`:
  ```csharp
  public sealed class LoginWithPasswordHandler(
      IValidator<LoginWithPasswordCommand> validator, IUserRepository users, IUserAccountManager accounts,
      OtpService otp, ILoginAuditRepository audit, IUnitOfWork uow, TimeProvider clock)
      : ICommandHandler<LoginWithPasswordCommand, OtpRequestedDto>
  ```
- A handler's flow: **validate, then load, then apply domain behaviour, then persist with `uow.SaveChangesAsync(ct)`, then return a DTO.**
- Time comes from the injected **`TimeProvider clock`** (`clock.GetUtcNow().UtcDateTime`), not `DateTime.UtcNow`.
- The signed-in user comes from **`ICurrentUser`** (`current.UserId`). A handler that needs one returns `IdentityErrors.Unauthenticated` when it is null. Commands never carry the caller's own user id from the client.
- Handlers do not call each other. Shared logic goes in a service in `Common/` (`OtpService`, `SessionService`, `QuickLoginDisabler`, `RegistrationChecks`), registered as scoped.

### 5.3 DTOs and mapping **[Established]**
- Response DTOs are **`sealed record`s named `<Thing>Dto`** in `Application/Dtos/` (`SessionDto`, `UserProfileDto`, `RuleDto`).
- Contracts DTOs are `sealed record`s in `Contracts/Dtos/` and expose enums as strings.
- **Mapping is manual**, using extension methods in the static `Mapping` class (`user.ToProfile(rules)`, `rule.ToDto()`). **No AutoMapper.** Entities never leave the Application layer.
- Enums in DTOs are strings (`u.UserType.ToString()`), and languages are `"ar"`/`"en"` codes.

### 5.4 Validation **[Established]**
- **FluentValidation 12.** An `AbstractValidator<TCommand>` per command, in the same file, using primitive checks and domain helpers (`Must(EmailAddress.IsValid)`).
- The handler injects `IValidator<T>` and calls the shared extension **`await validator.CheckAsync(c, ct)`**, which returns `null` when valid or a single `validation.failed` `Error`. The first line of a handler is:
  ```csharp
  if (await validator.CheckAsync(c, ct) is { } invalid) return invalid;
  ```
- Input-format validation belongs in the validator. Business rules belong in the Domain or in an Application service.

### 5.5 Results and errors **[Established]**
- Use cases return **`Result<T>`** or `Result<Unit>`. **They do not throw for expected failures.**
- Return an `Error` directly. The implicit conversion turns it into a failed `Result<T>` (`return IdentityErrors.InvalidCredentials;`).
- Application errors are static fields in a static class in `Application/Common/` (`IdentityErrors`). Domain errors are in the Domain (`UserErrors`). Do not duplicate one in the other.
- Pick the `ErrorType` so that the HTTP status is right ([section 7.4](#74-http-status-codes)).
- Exceptions are for the unexpected and for infrastructure faults: `UniqueConstraintViolationException` (raised by `UnitOfWork`), `ExternalIntegrationException` (an integration is not configured). The Application declares them in `Abstractions/Ports.cs`.
- Security-sensitive handlers answer with the **same error** for different failure causes (a social-only account gets the same `InvalidCredentials` as a wrong password) and write a `LoginAudit` row.

### 5.6 Interfaces and abstractions (ports) **[Established]**
- Everything the Application needs from outside is an interface in `Application/Abstractions/Ports.cs`, **implemented in Infrastructure**.
- **Repositories are per aggregate or concern**, not generic: `IUserRepository`, `IOtpRepository`, `ISessionRepository`, `IQuickLoginRepository`, `ILoginAuditRepository`.
  - Writes are synchronous **`void Add(entity)`**. Reads are `Task<T?> Get...Async(..., CancellationToken ct)`. Collections are returned as `IReadOnlyList<T>`.
  - There is no `Update` or `Remove`. Tracked entities are changed through domain methods and saved by the unit of work.
  - Optional related data is requested with a flags enum (`UserIncludes`), not with an `IQueryable`.
  - Method names say what they do (`GetByNormalizedEmailAsync`, `EmailExistsAsync`, `TryConsumeChallengeAsync`).
- **`IUnitOfWork`** (`SaveChangesAsync`, `ExecuteInTransactionAsync`) is the only way to commit. Handlers never see a DbContext.
- A port's XML summary states its contract and security expectations (for example "the code itself is never stored or logged").
- Time-dependent options live in an options class registered as a singleton (`IdentitySecurityOptions`). Defaults are the confirmed SRS values.

### 5.7 Application services **[Established]**
- Cross-use-case helpers are `public sealed class`es in `Common/` or `Services/`, registered as scoped in `DependencyInjection`. They take ports in the constructor.
- A class that implements a Contracts interface goes in `Services/` and is registered with `services.AddScoped<IContract, Impl>()`.

---

## 6. Infrastructure layer rules

### 6.1 DbContext **[Established]**
- One DbContext per module: `<Module>DbContext`, `public sealed partial class`, primary constructor with `DbContextOptions<<Module>DbContext>`. Users & Identity derives from `IdentityDbContext`.
- It has `public const string Schema = "<schema>";` and one `DbSet<T>` per entity (expression-bodied: `public DbSet<FamilyLink> FamilyLinks => Set<FamilyLink>();`).
- `OnModelCreating` does, in this order: `HasDefaultSchema(Schema)`, `ApplyConfigurationsFromAssembly(...)`, then the **snake_case column naming loop** for every property without an explicit column name.
- `ConfigureConventions` sets `DateTime` and `DateTime?` to `datetime2(3)` with the UTC converters, and `DateOnly` to `date`.
- The module's own sequence is declared in the DbContext (`support.ticket_number_seq`).
- A **`<Module>DbContextFactory`** (`IDesignTimeDbContextFactory`) exists per module for the EF tools. It reads **`ILMI_<MODULE>_CONNECTION`** (for example `ILMI_FAMILY_CONNECTION`) and falls back to a placeholder.

### 6.2 EF Core configurations **[Established]**
- **One `IEntityTypeConfiguration<T>` class per entity**, named `<Entity>Configuration`, in `Persistence/Configurations/`. Loaded by `ApplyConfigurationsFromAssembly`.
- Naming:
  | Item | Pattern | Example |
  |---|---|---|
  | Table | snake_case plural | `family_links`, `user_rule_history`, `login_audit` |
  | Column | snake_case (automatic) | `guardian_user_id`, `updated_at` |
  | Check constraint | `ck_<table>_<what>` | `ck_family_links_not_self` |
  | Unique index | `ux_<table>_<columns>` | `ux_family_links_active_pair` |
  | Index | `ix_<table>_<columns>` | `ix_notifications_user_created` |
- Standard property settings: `HasMaxLength`, `.IsUnicode(false)` for ASCII codes, `.IsRequired()`, `.ValueGeneratedNever()` when the id is created in code, `.HasDefaultValueSql("SYSUTCDATETIME()")` for created/updated times, `.IsRowVersion()` for `RowVersion`.
- **Enums:** `HasConversion<string>()` plus `HasMaxLength(n).IsUnicode(false)` plus a CHECK made by `SqlChecks.In<TEnum>("column")` (pass `nullable: true` when the column is nullable).
- **Foreign keys use `DeleteBehavior.Restrict`.** Exceptions that exist: `Cascade` for owned children (translations, ticket attachments, accessibility needs) and `SetNull` for `notification_deliveries.notification_id`.
- Use **filtered indexes** for partial uniqueness (`HasFilter("[status] = 'Active'")`).
- Use **CHECK constraints** for business invariants that the database can enforce (`ck_family_links_unlinked_at`, `ck_users_activation_expiry`, `ISJSON`).
- **Seed data** uses `HasData` with fixed ids from the domain constants (`RuleIds`).
- Hashes are `binary(32)`. Encrypted payloads are `varbinary(max)`.
- Mapping of a Domain/Identity split (table splitting) is described in the Users module README and enforced by tests. Do not change it casually.

### 6.3 Interceptors and audit **[Established]**
- `AuditSaveChangesInterceptor` sets `CreatedAt/CreatedBy` and `UpdatedOn/UpdatedBy` for `IAuditable` entities and rejects updates and deletes of `IAppendOnly` entities. `ICurrentUser` supplies the actor.
- A bulk `ExecuteUpdate` bypasses the interceptor and must set the audit columns itself.

### 6.4 Repositories and unit of work **[Established]**
- Repository classes are `public sealed class <Name>Repository(<Module>DbContext db) : I<Name>Repository`, in `Persistence/Repositories/`, with a primary constructor.
- Read-only queries use `AsNoTracking()` (`GetRulesAsync`). Queries that feed a domain operation are tracked.
- `UnitOfWork` translates SQL Server unique-index errors (2601, 2627) into `UniqueConstraintViolationException` carrying the constraint name. Use that exception to detect duplicates.
- Transactions use `db.Database.CreateExecutionStrategy()` (`ExecuteInTransactionAsync`).

### 6.5 Migrations **[Established]**
- Per module, in `Persistence/Migrations/`, with the history table `__EFMigrationsHistory` in the module's own schema.
- Named `<Timestamp>_<PascalCaseName>` (`InitialUsersIdentity`, `AlignDefaultsAndIdentityKeyLengths`; the other five modules each have an `Initial<Module>` migration).
- **Migrations are never applied automatically.** Scripts and commands use `--project` and `--startup-project` of the Infrastructure project and `--context <Module>DbContext`.
- Never edit an applied migration. Add a new one. A migration is created only when a task asks for a schema change.

### 6.6 External services **[Established]**
- Adapters for external systems and security primitives live in `Infrastructure/ExternalServices/` and implement Application ports (`SecurePasswordGenerator`, `OtpCodeService`, `TokenService`, `AesGcmPayloadProtector`, `EcdsaQuickLoginCrypto`, `UserAccountManager`).
- Secrets come from user-secrets or environment variables and are bound to an options object by the Host (`IdentityCryptoOptions`). Do not commit them.
- An integration that is not yet configured fails loudly (`ExternalIntegrationException`), never silently. The email adapter is chosen by configuration: `BrevoIdentityEmailSender` when `UsersIdentity:Email:Brevo:ApiKey` is set, otherwise `UnconfiguredEmailSender`.
- A decision that must be exact under parallel requests (OTP attempts, cooldown, limits) takes the per-email lock `IOtpRepository.LockVerificationScopeAsync` inside `IUnitOfWork.ExecuteInTransactionAsync` and reads its state after taking it. Do not read, count and save without it.

### 6.7 Infrastructure dependency registration **[Established]**
See [section 2.6](#26-dependency-injection-and-module-registration-established). Each module registers its own DbContext, interceptor and repositories in its `Add<Module>Infrastructure` method.

### 6.8 Packages and versions
- **[Established]** Target `net10.0`. Packages are **pinned to the .NET 10 line** (EF Core 10.0.15, FluentValidation 12.2.0, Swashbuckle.AspNetCore 10.3.1). The README says the newest "latest" NuGet packages target .NET 11, so do not upgrade past the 10.x line.
- **[Established]** Each project's `.csproj` sets `TargetFramework`, `ImplicitUsings` and `Nullable` itself. There is no `Directory.Build.props`.
- Packages by layer: Domain, Contracts and SharedKernel have **none**. Application has FluentValidation. Infrastructure has EF Core and Identity.EntityFrameworkCore (email delivery uses the Brevo HTTP API through `HttpClient`, no package). Presentation uses `Microsoft.AspNetCore.App`. Only the Host has Swashbuckle.

---

## 7. API / Presentation layer rules

### 7.1 Controllers **[Established]**
- ASP.NET Core **controllers** (not minimal APIs). They are `public sealed class <Area>Controller : ControllerBase` in `Presentation/Controllers/<Area>/`.
- Attributes: `[ApiController]`, `[Route("api/<area>")]` (lowercase, kebab-case for multiple words: `api/auth`, `api/me`, `api/lookups`), `[Produces("application/json")]`. Secured controllers add `[Authorize(AuthenticationSchemes = SessionAuthentication.Scheme)]`.
- **No business logic in controllers.** An action receives the command, calls the handler and maps the result:
  ```csharp
  [HttpPost("login")]
  [ProducesResponseType<OtpRequestedDto>(StatusCodes.Status200OK)]
  public async Task<IActionResult> Login([FromBody] LoginWithPasswordCommand command,
      [FromServices] ICommandHandler<LoginWithPasswordCommand, OtpRequestedDto> handler, CancellationToken ct) =>
      (await handler.HandleAsync(command, ct)).ToActionResult(this);
  ```
- **Handlers are injected per action with `[FromServices]`**, not through the controller constructor. Actions are expression-bodied and take a `CancellationToken ct`.
- Action names are verbs (`RequestRegistration`, `VerifyLoginOtp`, `GetProfile`, `ReplaceAccessibilityNeeds`). XML summaries describe the endpoint and cite the SRS step.
- Route pattern: POST for commands that start a step, PUT to replace, GET for reads, nested paths for sub-resources (`api/me/settings`).

### 7.2 Request and response models **[Established]**
- **The Application command/query record is the request body** (`[FromBody] LoginWithPasswordCommand`). **The Application DTO is the response body.** The README mentions `Requests` and `Responses` folders in Presentation, but **none exists**.
- Do not return entities. Do not create a parallel request model unless approval is given.
- Enums serialise as strings (`JsonStringEnumConverter` is added in Presentation DI).
- **File endpoints are an exception** (approved 2026-12-03, `specs/001-attachments`):
  - **Upload** uses `multipart/form-data`. The action binds `IFormFile` and maps it to a command that takes a `Stream`, the file name and the content type. `IFormFile` never reaches Application.
  - **Download** returns the file bytes with `File(stream, contentType, fileName)`, not a JSON DTO, with `Content-Disposition: attachment` and `X-Content-Type-Options: nosniff`. The content type comes from the stored value, never from the client.
  - Errors on both still use `ApiResults` (ProblemDetails).
  - A size-limited upload needs a filter that answers **413** from `Content-Length` before the body is read, besides `[RequestSizeLimit]` and `[RequestFormLimits]`. Without it, MVC turns a form that fails to read, including Kestrel's own 413, into a 400. See `AttachmentsController.RejectLargerRequestsAttribute`.

### 7.3 API response structure
- **Established:** success returns the DTO directly (`200 OK` with the DTO, `201 Created` with the DTO, `204 No Content` for commands returning `Unit`). There is **no response envelope**.
- **Established:** failures are **RFC 7807 `ProblemDetails`** with `Title` = the error code, `Detail` = the message, and an extra **`code`** field. The mapping is in `ApiResults.ToActionResult`, `ToCreated` and `ToNoContent`. Always use these helpers.

### 7.4 HTTP status codes **[Established]**
`ErrorType` maps to status in `ApiResults.Problem`:

| ErrorType | HTTP |
|---|---|
| Validation | 400 |
| Unauthorized | 401 |
| Forbidden | 403 |
| NotFound | 404 |
| Conflict | 409 |
| Locked | 423 |
| Failure (and anything else) | 400 |

Success: `200` (query, or command with a body), `201` (create), `204` (command without a body). An integration that is not configured returns **503** with code `integration.not_configured`.

### 7.5 Authentication and authorization **[Established]**
- A custom authentication scheme, **`IlmiSession`**, authenticates `Authorization: Bearer <opaque session token>`. The session is looked up by the token's hash, so logout and revocation take effect at once. It is not JWT.
- Claims: `ClaimTypes.NameIdentifier` (user id), `ilmi:sid` (session id), `ilmi:user_type`.
- The Application layer reads the caller through `ICurrentUser` (`HttpCurrentUser` is the Presentation implementation).
- Authorization is per controller/action with `[Authorize(AuthenticationSchemes = SessionAuthentication.Scheme)]`. Public endpoints omit it and are described as public in their summary (`GET api/lookups/disability-types`).

### 7.6 Exception handling **[Established]**
- `app.UseExceptionHandler()` is configured in the Host. Presentation registers `AddProblemDetails()` and an `IExceptionHandler` (`IntegrationExceptionHandler`) that maps `ExternalIntegrationException` to 503.
- Expected failures never use exceptions. They are `Result` values.

### 7.7 API documentation
- **Established:** Swagger/OpenAPI is enabled in Development only, with a `session` bearer scheme definition.

---

## 8. General development rules

### 8.1 Principles
- **Avoid unnecessary abstractions [Established]:** there is no generic repository, no generic base entity, no mediator pipeline. Add an abstraction only when two real callers need it.
- **Keep implementations consistent with existing modules [Established]:** copy the closest existing example, then adapt.

### 8.2 Async/await **[Established]**
- Every I/O method is async, ends in `Async`, returns `Task`/`Task<T>`, and takes `CancellationToken ct` as the **last** parameter. Pass `ct` through every call.
- Do not block on tasks (`.Result`, `.Wait()`).
- Contracts interfaces use `CancellationToken ct = default`. Application ports take a required `ct`.
- The code does not use `ConfigureAwait(false)`. Do not add it.

### 8.3 Nullable reference types **[Established]**
- Enabled in every project. Use `?` for optional values and the `= ""` / `= []` defaults on non-nullable properties. Avoid `!` except where a framework guarantees non-null (`result.Error!` after checking `IsFailure`).

### 8.4 Error and exception handling
See [sections 4.6, 5.5 and 7.6](#46-domain-errors-and-business-rules-established). Summary: `Result` for expected failures, exceptions for faults, stable machine-readable error codes, same answer for different security failures.

### 8.5 Logging
- **Established security rules:** never log OTP codes, passwords, tokens, keys or payloads. Mask emails where they are stored for audit (`LoginAudit.EmailMasked`).
- A command record that carries a secret (a password, an OTP code, an ID token, a signature) overrides `ToString()` to print `***` for it. Controllers bind the command records directly and ASP.NET logs action arguments with `ToString()` at Trace level, so the default record output would write the secret to the log (test `API-008` guards this).

### 8.6 Time **[Established]**
- All instants are **UTC** `DateTime`. Application code uses `TimeProvider` (injected). Domain code takes `now` as a parameter. The database stores `datetime2(3)` and default `SYSUTCDATETIME()`.

### 8.7 Security **[Established]**
- Store **hashes** of codes and tokens, never the values (`CodeHash`, `RefreshTokenHash`). Encrypt payloads with `IPayloadProtector`. Single-use secrets are consumed atomically (`TryConsumeChallengeAsync`).
- Secrets and connection strings come from user-secrets or environment variables.

### 8.8 Documentation and comments
- `///` summaries state business meaning, SRS references and reasons. Inline comments explain *why*. Document any open business decision where it is coded.
- Keep the module README and `docs/` current when behaviour changes.

### 8.9 Testing **[Established]**
- xUnit. `Ilmi.ArchitectureTests` (structure), `Ilmi.Modules.UsersIdentity.Tests` (`DomainTests`, `FlowTests`, `HttpFlowTests`, `PersistenceTests`), `Ilmi.Modules.Platform.Tests` (same shape, for attachments; the HTTP tests sign in through the real Users & Identity flow), `Ilmi.IntegrationTests` (host smoke).
- Persistence and flow tests run against SQL Server LocalDB and apply the real migrations. They create and drop their own database (`ILMI_TEST_SQLSERVER` overrides the server).

### 8.10 Build and run
```powershell
dotnet build Ilmi.sln
dotnet test Ilmi.sln
```

---

## 9. Checklists for common tasks

**A new use case in a module**
0. For a feature that spans layers or modules, write `specs/<NNN>-<name>/` first ([section 12](#12-feature-specs-specs-workflow)).
1. Read this document, the module README and the Users & Identity use cases.
2. Domain: add or extend entity behaviour and `*Errors` if a rule is involved.
3. Application: add the command/query record, validator and handler in one file under `Commands|Queries/<Area>/`. Add any DTO and a `Mapping` extension. Add ports to `Abstractions/Ports.cs` only if something new is needed. Do not touch `DependencyInjection` unless a new service class is added (handlers and validators register themselves).
4. Infrastructure: implement new ports (repository methods, adapters). Add a configuration and a migration **only if the schema changes**.
5. Presentation: add an action that injects the handler and returns `.ToActionResult(this)`.
6. Tests: domain tests for the rule, a flow test for the use case. Run `dotnet test Ilmi.sln`.

**A new entity**
1. Domain: follow [section 3.2](#32-domain-entities-established) (sealed, private ctor, private setters, `Create` factory, audit interface if it has audit columns).
2. Infrastructure: `<Entity>Configuration`, `DbSet` in the DbContext, table/index/constraint names per [section 6.2](#62-ef-core-configurations-established). Cross-module ids as plain columns with no FK.
3. Add a migration only when the task asks for a schema change.
4. Update `docs/Database-Documentation.md` when the schema changes.

**Calling another module**
1. Find or add an interface and DTOs in that module's `Contracts` project.
2. Reference only that module's `Contracts` project. Run the architecture tests.
3. The owning module implements and registers the interface.

---

## 10. What exists today (summary)

| Concern | Established choice |
|---|---|
| Style | Modular Monolith, Clean Architecture per module, five projects per module |
| Use cases | Custom `ICommandHandler`/`IQueryHandler`, `Result<T>`, no MediatR |
| Validation | FluentValidation, one validator per command, same file |
| Mapping | Manual extension methods, no AutoMapper |
| Persistence | EF Core + SQL Server, one DbContext and schema per module, specific repositories, `IUnitOfWork` |
| IDs | Sequential `Guid` (aggregates), `short` (lookups), `long` identity (logs) |
| Enums | PascalCase, stored as strings with CHECK constraints |
| Errors | `Result`/`Error` with stable codes, mapped to ProblemDetails |
| API | Controllers, command as request body, DTO as response, no envelope, no versioning |
| Auth | Opaque session bearer token (`IlmiSession`) |
| Time | UTC, `TimeProvider`, `datetime2(3)` |

---

## 11. Key rules in one list

1. Five projects per module. Dependencies point inward. Another module is reached only through its `Contracts`.
2. No cross-schema foreign keys. Cross-module references are plain ids.
3. Entities are `sealed`, have a private constructor and private setters, and are created through `Create` or a constructor. They protect their own rules.
4. Use cases are records plus a validator plus a handler in one file. They return `Result<T>`.
5. Controllers contain no logic. They call the handler and use `ApiResults`.
6. Tables, columns, indexes and constraints are snake_case with the `ck_`, `ux_`, `ix_` prefixes. Enums are stored as strings with a CHECK.
7. Foreign keys are `Restrict` unless the child is owned.
8. Migrations are never applied automatically and applied migrations are never edited.
9. UTC everywhere. Time is injected.
10. Do not add patterns, packages or modules without approval, and update this document when one is approved.

---

## 12. Feature specs (`specs/` workflow)

Every feature that adds or changes behaviour across layers or modules starts with a spec folder, written **before** any code.

```text
specs/<NNN>-<feature-name>/
  spec.md    WHAT and WHY: goals, scope, out of scope, user stories with acceptance criteria,
             requirements, open questions marked [NEEDS CLARIFICATION]. No technology details.
  plan.md    HOW: a "Constitution check" table that maps each decision to a section of this document,
             contracts, endpoints, data model, validation, migrations, risks. Any deviation is listed
             for approval (Mandatory rule 6).
  tasks.md   An ordered checklist per layer (Domain, Contracts, Application, Infrastructure,
             Presentation, Tests, Docs). Each task names the guideline it follows.
```

Rules:
1. `NNN` is a three-digit sequence (`001`, `002`, ...). Folder names are kebab-case.
2. spec.md carries a status line: `**Status:** Draft | Approved | Implemented`.
   - **Draft** while questions or deviations are open.
   - **Approved** when spec.md has no open `[NEEDS CLARIFICATION]` item and every deviation in plan.md is approved.
   - **Implemented** when every task is ticked and the success criteria are met.
3. This document is the constitution. If a plan needs to break a rule here, the plan says so and waits for approval.
4. Code starts only when the spec is **Approved**.
5. Data changes follow the database design documents in `docs/db-final/`. The spec links to them and does not repeat them.
6. When the feature is done, tick its tasks, set the status to **Implemented**, and update this document if an approved change was introduced (Mandatory rule 10).
7. Small fixes inside one layer do not need a spec folder.
