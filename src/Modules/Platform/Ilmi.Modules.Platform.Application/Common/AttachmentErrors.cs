using FluentValidation;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Application.Common;

public static class AttachmentErrors
{
    public static readonly Error Unauthenticated = Error.Unauthorized("auth.unauthenticated", "Authentication is required.");
    public static readonly Error Empty = Error.Validation("attachment.empty", "The file is empty.");
    public static readonly Error TooLarge = Error.Validation("attachment.too_large", "The file is larger than the allowed size.");
    public static readonly Error TypeNotAllowed = Error.Validation("attachment.type_not_allowed", "This file type is not allowed.");
    /// <summary>Missing, soft-deleted, or (for delete) not uploaded by the caller. The same answer for all three, on purpose.</summary>
    public static readonly Error NotFound = Error.NotFound("attachment.not_found", "The attachment was not found.");
    /// <summary>The row exists but its file is missing in storage.</summary>
    public static readonly Error ContentMissing = Error.NotFound("attachment.content_missing", "The attachment's content is not available.");

    public static Error ValidationFailed(FluentValidation.Results.ValidationResult result) =>
        Error.Validation("validation.failed", string.Join(" ", result.Errors.Select(e => e.ErrorMessage).Distinct()));
}

internal static class ValidationExtensions
{
    /// <summary>Returns null when valid; otherwise a single validation error carrying every message.</summary>
    public static async Task<Error?> CheckAsync<T>(this IValidator<T> validator, T instance, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        return result.IsValid ? null : AttachmentErrors.ValidationFailed(result);
    }
}
