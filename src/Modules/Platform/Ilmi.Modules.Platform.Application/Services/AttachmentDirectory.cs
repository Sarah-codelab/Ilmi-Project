using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Application.Dtos;
using Ilmi.Modules.Platform.Contracts.Dtos;
using Ilmi.Modules.Platform.Contracts.Services;

namespace Ilmi.Modules.Platform.Application.Services;

/// <summary>Implements the public <see cref="IAttachmentDirectory"/> contract. Other modules never see the entity.</summary>
public sealed class AttachmentDirectory(IAttachmentRepository attachments, IUnitOfWork uow, TimeProvider clock) : IAttachmentDirectory
{
    public async Task<AttachmentInfoDto?> GetAsync(Guid attachmentId, CancellationToken ct = default) =>
        (await attachments.FindActiveAsync(attachmentId, ct))?.ToInfo();

    public async Task<IReadOnlyList<AttachmentInfoDto>> GetManyAsync(IReadOnlyCollection<Guid> attachmentIds, CancellationToken ct = default) =>
        (await attachments.FindActiveManyAsync(attachmentIds, ct)).Select(a => a.ToInfo()).ToList();

    public async Task MarkDeletedAsync(Guid attachmentId, Guid? deletedByUserId, CancellationToken ct = default)
    {
        var attachment = await attachments.GetActiveForUpdateAsync(attachmentId, ct);
        if (attachment is null) return;                // missing or already deleted: nothing to do
        attachment.MarkDeleted(deletedByUserId, clock.GetUtcNow().UtcDateTime);
        await uow.SaveChangesAsync(ct);
    }
}
