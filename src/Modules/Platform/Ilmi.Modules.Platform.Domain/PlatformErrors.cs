using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Domain;

/// <summary>Domain-level failures of the Platform module. Codes are stable and surfaced to API clients.</summary>
public static class PlatformErrors
{
    public static readonly Error FileNameRequired = Error.Validation("attachment.file_name_required", "A file name is required (max 255 characters).");
    public static readonly Error ExtensionInvalid = Error.Validation("attachment.extension_invalid", "The file must have an extension of 1 to 10 letters or digits.");
    public static readonly Error ContentTypeRequired = Error.Validation("attachment.content_type_required", "A content type is required (max 150 characters).");
    public static readonly Error SizeInvalid = Error.Validation("attachment.size_invalid", "The file size must be greater than zero.");
    public static readonly Error HashInvalid = Error.Validation("attachment.hash_invalid", "The content hash must be a 32-byte SHA-256 value.");
}
