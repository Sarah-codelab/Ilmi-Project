using Ilmi.Modules.Platform.Contracts.Dtos;

namespace Ilmi.Modules.Platform.Contracts.Services;

/// <summary>
/// Public access to platform.attachments for other modules. A module stores an attachment id in its own link table
/// (no foreign key across modules) and checks it through this port. This is an existence check only:
/// read authorization belongs to the module that links the attachment.
/// </summary>
public interface IAttachmentDirectory
{
    /// <summary>Metadata of an attachment that exists and is not soft-deleted; null otherwise. No ownership check: the caller decides.</summary>
    Task<AttachmentInfoDto?> GetAsync(Guid attachmentId, CancellationToken ct = default);

    /// <summary>The active attachments among the ids. Missing and deleted ids are simply left out.</summary>
    Task<IReadOnlyList<AttachmentInfoDto>> GetManyAsync(IReadOnlyCollection<Guid> attachmentIds, CancellationToken ct = default);

    /// <summary>Soft delete. Idempotent: a missing or already deleted id changes nothing. <paramref name="deletedByUserId"/> is null when the system does it.</summary>
    Task MarkDeletedAsync(Guid attachmentId, Guid? deletedByUserId, CancellationToken ct = default);
}
