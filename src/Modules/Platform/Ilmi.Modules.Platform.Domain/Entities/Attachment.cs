using System.Globalization;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Domain.Entities;

/// <summary>
/// platform.attachments: one uploaded file, shared by every module (design revision 3, specs/001-attachments).
/// The file itself is in storage; this row holds its metadata. Modules link to it from their own link tables
/// and check it through Platform.Contracts.IAttachmentDirectory (there is no foreign key across modules).
/// </summary>
public sealed class Attachment
{
    public const int MaxFileNameLength = 255;
    public const int MaxExtensionLength = 10;
    public const int MaxContentTypeLength = 150;
    public const int MaxStoragePathLength = 500;
    public const int HashLength = 32;

    private Attachment() { }

    /// <summary>
    /// Creates the metadata of a new upload. The stored name and the storage path are built here from the id and the upload time,
    /// never from the client's file name, so two uploads called "cv.pdf" never collide.
    /// Size and type limits are the caller's business rules (AttachmentOptions); this method only enforces what is always true.
    /// </summary>
    public static Result<Attachment> Create(string originalFileName, string fileExtension, string contentType, long sizeBytes,
        byte[]? sha256, Guid? uploadedBy, DateTime now)
    {
        var name = originalFileName?.Trim() ?? "";
        if (name.Length == 0 || name.Length > MaxFileNameLength) return PlatformErrors.FileNameRequired;

        var extension = NormalizeExtension(fileExtension);
        if (extension.Length == 0 || extension.Length > MaxExtensionLength || !extension.All(char.IsAsciiLetterOrDigit))
            return PlatformErrors.ExtensionInvalid;

        var type = contentType?.Trim() ?? "";
        if (type.Length == 0 || type.Length > MaxContentTypeLength) return PlatformErrors.ContentTypeRequired;

        if (sizeBytes <= 0) return PlatformErrors.SizeInvalid;
        if (sha256 is not null && sha256.Length != HashLength) return PlatformErrors.HashInvalid;

        var id = SequentialGuid.Create();
        var storedFileName = $"{id:N}.{extension}";
        return new Attachment
        {
            Id = id,
            OriginalFileName = name,
            StoredFileName = storedFileName,
            FileExtension = extension,
            ContentType = type,
            SizeBytes = sizeBytes,
            StoragePath = BuildStoragePath(now, storedFileName),
            Sha256 = sha256,
            UploadedBy = uploadedBy,
            UploadedAt = now,
        };
    }

    /// <summary>
    /// The storage key: always RELATIVE, forward slashes, "attachments/{yyyy}/{MM}/{storedFileName}".
    /// Never an absolute path; the storage adapter resolves it against its own root. Invariant culture, so the year is always Gregorian.
    /// </summary>
    private static string BuildStoragePath(DateTime now, string storedFileName) =>
        string.Create(CultureInfo.InvariantCulture, $"attachments/{now:yyyy}/{now:MM}/{storedFileName}");

    /// <summary>Lower case, without a leading dot ("PDF" and ".pdf" both become "pdf").</summary>
    public static string NormalizeExtension(string? extension) => (extension ?? "").Trim().TrimStart('.').ToLowerInvariant();

    public Guid Id { get; private set; }
    /// <summary>The name as uploaded. Display and download only; never used as a path.</summary>
    public string OriginalFileName { get; private set; } = "";
    /// <summary>The name generated for storage: "{id:N}.{extension}".</summary>
    public string StoredFileName { get; private set; } = "";
    /// <summary>Lower case, no dot. Which extensions are allowed is decided by the caller.</summary>
    public string FileExtension { get; private set; } = "";
    /// <summary>MIME type chosen by the server from the extension, never taken from the client.</summary>
    public string ContentType { get; private set; } = "";
    public long SizeBytes { get; private set; }
    /// <summary>Relative storage key (never an absolute path): "attachments/{yyyy}/{MM}/{StoredFileName}". Unique.</summary>
    public string StoragePath { get; private set; } = "";
    /// <summary>SHA-256 of the content. Optional in the table; always set by uploads.</summary>
    public byte[]? Sha256 { get; private set; }
    /// <summary>
    /// Logical reference to users.users.id (no foreign key across modules). Nullable on purpose: uploads need a signed-in user today,
    /// but guest uploads may be added later without a schema change.
    /// </summary>
    public Guid? UploadedBy { get; private set; }
    public DateTime UploadedAt { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    /// <summary>Logical reference to users.users.id. Null when the system deleted the file.</summary>
    public Guid? DeletedBy { get; private set; }

    public bool IsUploadedBy(Guid userId) => UploadedBy == userId;

    /// <summary>Soft delete. The row stays; a clean-up job removes the stored file later. Deleting twice changes nothing.</summary>
    public void MarkDeleted(Guid? deletedBy, DateTime now)
    {
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedAt = now;
        DeletedBy = deletedBy;
    }
}
