using Ilmi.Modules.Platform.Domain.Entities;

namespace Ilmi.Modules.Platform.Application.Abstractions;

// ---------------------------------------------------------------------------------- persistence
public interface IUnitOfWork
{
    /// <exception cref="UniqueConstraintViolationException">A unique index rejected the write.</exception>
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Raised by the unit of work when SQL Server rejects a write on a unique index (errors 2601 and 2627).</summary>
public sealed class UniqueConstraintViolationException(string constraintName) : Exception($"Unique constraint violated: {constraintName}")
{
    public string ConstraintName { get; } = constraintName;
}

/// <summary>platform.attachments. "Active" means the row exists and is not soft-deleted.</summary>
public interface IAttachmentRepository
{
    void Add(Attachment attachment);

    /// <summary>Read only (not tracked). Null when the attachment is missing or soft-deleted.</summary>
    Task<Attachment?> FindActiveAsync(Guid id, CancellationToken ct);

    /// <summary>Read only (not tracked). Returns the active attachments among <paramref name="ids"/>; missing and deleted ids are left out.</summary>
    Task<IReadOnlyList<Attachment>> FindActiveManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);

    /// <summary>Tracked, for a change saved by the unit of work. Null when the attachment is missing or soft-deleted.</summary>
    Task<Attachment?> GetActiveForUpdateAsync(Guid id, CancellationToken ct);
}

// ---------------------------------------------------------------------------------- file storage
/// <summary>
/// Where the bytes live. <c>storagePath</c> is always the RELATIVE key from <see cref="Attachment.StoragePath"/>
/// ("attachments/{yyyy}/{MM}/{id}.{ext}"); each adapter resolves it against its own root. Never an absolute path.
/// </summary>
/// <exception cref="ExternalIntegrationException">No storage is configured in this environment (answered as 503).</exception>
public interface IFileStorage
{
    /// <summary>Stores new content. Never overwrites an existing file.</summary>
    Task SaveAsync(string storagePath, Stream content, CancellationToken ct);

    /// <summary>Opens the stored content for reading; null when no file exists at <paramref name="storagePath"/>. The caller disposes the stream.</summary>
    Task<Stream?> OpenReadAsync(string storagePath, CancellationToken ct);
}

// ---------------------------------------------------------------------------------- integrations and the caller
/// <summary>An external integration (here: file storage) is not configured. The Presentation layer answers 503 integration.not_configured.</summary>
public sealed class ExternalIntegrationException(string integration, string message) : Exception(message)
{
    public string Integration { get; } = integration;
}

/// <summary>The signed-in user of the current request (module-local copy of the Users &amp; Identity port).</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
}
