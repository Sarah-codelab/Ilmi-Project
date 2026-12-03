using Ilmi.Modules.Platform.Domain.Entities;

namespace Ilmi.Modules.Platform.Application;

/// <summary>
/// Upload limits (spec C3). Defaults: 3 MB, and jpg, jpeg, png, pdf, pptx, doc, docx.
/// The stored content type always comes from <see cref="KnownContentTypes"/>, never from the client.
/// Checked at start-up (ValidateOnStart, registered by AddPlatformPresentation): see <see cref="GetProblems"/>.
/// </summary>
public sealed class AttachmentOptions
{
    public const long DefaultMaxSizeBytes = 3 * 1024 * 1024;   // 3,145,728

    /// <summary>The server's extension -> MIME map. An allowed extension must be in this map.</summary>
    public static readonly IReadOnlyDictionary<string, string> KnownContentTypes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["jpg"] = "image/jpeg",
        ["jpeg"] = "image/jpeg",
        ["png"] = "image/png",
        ["pdf"] = "application/pdf",
        ["pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        ["doc"] = "application/msword",
        ["docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
    };

    public long MaxSizeBytes { get; set; } = DefaultMaxSizeBytes;

    /// <summary>Lower case, without a dot. Compared after <see cref="Attachment.NormalizeExtension"/>.</summary>
    public string[] AllowedExtensions { get; set; } = ["jpg", "jpeg", "png", "pdf", "pptx", "doc", "docx"];

    /// <summary>True when the extension is allowed; <paramref name="contentType"/> is then the server's MIME type for it.</summary>
    public bool TryGetContentType(string? extension, out string contentType)
    {
        var normalized = Attachment.NormalizeExtension(extension);
        contentType = "";
        return AllowedExtensions.Any(e => Attachment.NormalizeExtension(e) == normalized)
               && KnownContentTypes.TryGetValue(normalized, out contentType!);
    }

    /// <summary>Every reason these options cannot be used; empty when they are valid. <paramref name="maxRequestBytes"/> is the HTTP request limit.</summary>
    public IReadOnlyList<string> GetProblems(long maxRequestBytes)
    {
        var problems = new List<string>();
        if (MaxSizeBytes <= 0) problems.Add("Attachments: MaxSizeBytes must be greater than 0.");
        if (MaxSizeBytes >= maxRequestBytes)
            problems.Add($"Attachments: MaxSizeBytes ({MaxSizeBytes}) must be smaller than the upload request limit ({maxRequestBytes}).");
        if (AllowedExtensions is not { Length: > 0 }) problems.Add("Attachments: AllowedExtensions must not be empty.");
        else
            foreach (var extension in AllowedExtensions.Where(e => !KnownContentTypes.ContainsKey(Attachment.NormalizeExtension(e))))
                problems.Add($"Attachments: the extension '{extension}' has no server-side content type.");
        return problems;
    }
}
