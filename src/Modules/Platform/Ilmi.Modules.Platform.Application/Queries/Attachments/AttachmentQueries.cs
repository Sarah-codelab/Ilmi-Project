using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Application.Common;
using Ilmi.Modules.Platform.Application.Dtos;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Application.Queries.Attachments;

// Access rule (spec FR-006): any signed-in user may read the details and the content. There is NO ownership check on purpose;
// real read authorization comes with the module that links attachments to an entity (spec section 8).

// ============================================================ details (US2)
public sealed record GetAttachmentQuery(Guid Id) : IQuery<AttachmentDto>;

public sealed class GetAttachmentHandler(ICurrentUser current, IAttachmentRepository attachments) : IQueryHandler<GetAttachmentQuery, AttachmentDto>
{
    public async Task<Result<AttachmentDto>> HandleAsync(GetAttachmentQuery q, CancellationToken ct)
    {
        if (current.UserId is null) return AttachmentErrors.Unauthenticated;
        var attachment = await attachments.FindActiveAsync(q.Id, ct);
        return attachment is null ? AttachmentErrors.NotFound : attachment.ToDto();
    }
}

// ============================================================ download (US2, D2)
public sealed record GetAttachmentContentQuery(Guid Id) : IQuery<AttachmentContent>;

/// <summary>Opens the stream LAST, after every check, so no failure path leaves an open stream behind.</summary>
public sealed class GetAttachmentContentHandler(ICurrentUser current, IAttachmentRepository attachments, IFileStorage storage)
    : IQueryHandler<GetAttachmentContentQuery, AttachmentContent>
{
    public async Task<Result<AttachmentContent>> HandleAsync(GetAttachmentContentQuery q, CancellationToken ct)
    {
        if (current.UserId is null) return AttachmentErrors.Unauthenticated;
        var attachment = await attachments.FindActiveAsync(q.Id, ct);
        if (attachment is null) return AttachmentErrors.NotFound;
        var content = await storage.OpenReadAsync(attachment.StoragePath, ct);
        return content is null ? AttachmentErrors.ContentMissing : new AttachmentContent(attachment.ToDto(), content);
    }
}
