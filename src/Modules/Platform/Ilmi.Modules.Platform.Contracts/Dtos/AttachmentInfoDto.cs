namespace Ilmi.Modules.Platform.Contracts.Dtos;

/// <summary>Metadata of an active (not soft-deleted) attachment, for other modules. The storage location is never exposed.</summary>
public sealed record AttachmentInfoDto(
    Guid Id, string OriginalFileName, string FileExtension, string ContentType,
    long SizeBytes, byte[]? Sha256, Guid? UploadedByUserId, DateTime UploadedAt);
