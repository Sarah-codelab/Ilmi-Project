using Ilmi.Modules.Platform.Contracts.Dtos;
using Ilmi.Modules.Platform.Domain.Entities;

namespace Ilmi.Modules.Platform.Application.Dtos;

/// <summary>What the API returns for an attachment. Never the storage path or the stored name.</summary>
public sealed record AttachmentDto(
    Guid Id, string OriginalFileName, string FileExtension, string ContentType, long SizeBytes, Guid? UploadedByUserId, DateTime UploadedAt);

/// <summary>A download: the metadata and the open content. The receiver disposes <see cref="Content"/> (FileStreamResult does it).</summary>
public sealed record AttachmentContent(AttachmentDto Attachment, Stream Content);

public static class Mapping
{
    public static AttachmentDto ToDto(this Attachment a) =>
        new(a.Id, a.OriginalFileName, a.FileExtension, a.ContentType, a.SizeBytes, a.UploadedBy, a.UploadedAt);

    public static AttachmentInfoDto ToInfo(this Attachment a) =>
        new(a.Id, a.OriginalFileName, a.FileExtension, a.ContentType, a.SizeBytes, a.Sha256, a.UploadedBy, a.UploadedAt);
}
