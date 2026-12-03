using System.Security.Cryptography;
using FluentValidation;
using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Application.Common;
using Ilmi.Modules.Platform.Application.Dtos;
using Ilmi.Modules.Platform.Domain.Entities;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Application.Commands.Attachments;

// ============================================================ upload (US1). The Presentation maps the multipart file to this command (D1);
// IFormFile never reaches the Application layer.
/// <param name="Content">The uploaded bytes. Owned by the caller (it disposes the stream).</param>
/// <param name="FileName">The client's file name. Stored for display only; never used in a path.</param>
/// <param name="ContentType">The client's header. Ignored on purpose (FR-010): the stored type comes from the server's extension map.</param>
/// <param name="SizeBytes">The declared size. The real size is counted while reading.</param>
public sealed record UploadAttachmentCommand(Stream Content, string FileName, string ContentType, long SizeBytes) : ICommand<AttachmentDto>;

public sealed class UploadAttachmentValidator : AbstractValidator<UploadAttachmentCommand>
{
    public UploadAttachmentValidator()
    {
        RuleFor(x => x.Content).NotNull();
        RuleFor(x => UploadAttachmentHandler.DisplayName(x.FileName))
            .NotEmpty().MaximumLength(Attachment.MaxFileNameLength).OverridePropertyName("FileName");
        RuleFor(x => Path.GetExtension(UploadAttachmentHandler.DisplayName(x.FileName)))
            .Must(e => e.Length > 1).WithMessage("The file name must have an extension.").OverridePropertyName("FileName");
    }
}

public sealed class UploadAttachmentHandler(
    IValidator<UploadAttachmentCommand> validator, ICurrentUser current, AttachmentOptions options,
    IAttachmentRepository attachments, IFileStorage storage, IUnitOfWork uow, TimeProvider clock)
    : ICommandHandler<UploadAttachmentCommand, AttachmentDto>
{
    public async Task<Result<AttachmentDto>> HandleAsync(UploadAttachmentCommand c, CancellationToken ct)
    {
        if (current.UserId is not { } userId) return AttachmentErrors.Unauthenticated;
        if (await validator.CheckAsync(c, ct) is { } invalid) return invalid;

        var fileName = DisplayName(c.FileName);
        var extension = Attachment.NormalizeExtension(Path.GetExtension(fileName));
        if (!options.TryGetContentType(extension, out var contentType)) return AttachmentErrors.TypeNotAllowed;
        if (c.SizeBytes > options.MaxSizeBytes) return AttachmentErrors.TooLarge;

        // Bounded copy: the request limit (3.5 MiB) and MaxSizeBytes (3 MB) cap the memory. Read one byte past the limit to detect a larger body.
        using var buffer = new MemoryStream();
        if (!await CopyAtMostAsync(c.Content, buffer, options.MaxSizeBytes + 1, ct)) return AttachmentErrors.TooLarge;
        if (buffer.Length == 0) return AttachmentErrors.Empty;
        if (buffer.Length > options.MaxSizeBytes) return AttachmentErrors.TooLarge;

        buffer.Position = 0;
        var sha256 = await SHA256.HashDataAsync(buffer, ct);

        var created = Attachment.Create(fileName, extension, contentType, buffer.Length, sha256, userId, clock.GetUtcNow().UtcDateTime);
        if (created.IsFailure) return created.Error!;
        var attachment = created.Value;

        // The file first, then the row: a row never exists without its file. A failed save leaves an orphan file for F002.
        buffer.Position = 0;
        await storage.SaveAsync(attachment.StoragePath, buffer, ct);
        attachments.Add(attachment);
        await uow.SaveChangesAsync(ct);
        return attachment.ToDto();
    }

    /// <summary>The client's name without any directory part (some browsers send a full path).</summary>
    internal static string DisplayName(string? fileName)
    {
        var name = (fileName ?? "").Trim();
        var slash = name.LastIndexOfAny(['/', '\\']);
        return (slash >= 0 ? name[(slash + 1)..] : name).Trim();
    }

    /// <summary>Copies up to <paramref name="limit"/> bytes. Returns false when the source still had more.</summary>
    private static async Task<bool> CopyAtMostAsync(Stream source, Stream target, long limit, CancellationToken ct)
    {
        var chunk = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(chunk, ct)) > 0)
        {
            total += read;
            if (total > limit) return false;
            await target.WriteAsync(chunk.AsMemory(0, read), ct);
        }
        return true;
    }
}

// ============================================================ soft delete (US3): the uploader only
public sealed record DeleteAttachmentCommand(Guid Id) : ICommand<Unit>;

/// <summary>
/// Missing, already deleted and "uploaded by someone else" all answer the same attachment.not_found, so a caller cannot tell
/// whether an id exists. Nothing changes in those cases. The stored file stays until the clean-up job (F002).
/// </summary>
public sealed class DeleteAttachmentHandler(ICurrentUser current, IAttachmentRepository attachments, IUnitOfWork uow, TimeProvider clock)
    : ICommandHandler<DeleteAttachmentCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(DeleteAttachmentCommand c, CancellationToken ct)
    {
        if (current.UserId is not { } userId) return AttachmentErrors.Unauthenticated;
        var attachment = await attachments.GetActiveForUpdateAsync(c.Id, ct);
        if (attachment is null || !attachment.IsUploadedBy(userId)) return AttachmentErrors.NotFound;
        attachment.MarkDeleted(userId, clock.GetUtcNow().UtcDateTime);
        await uow.SaveChangesAsync(ct);
        return Unit.Value;
    }
}
