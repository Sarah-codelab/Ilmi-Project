using Ilmi.Modules.Platform.Application.Commands.Attachments;
using Ilmi.Modules.Platform.Application.Dtos;
using Ilmi.Modules.Platform.Application.Queries.Attachments;
using Ilmi.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ilmi.Modules.Platform.Presentation.Controllers;

/// <summary>
/// General attachments (specs/001-attachments). Every endpoint needs a session (401 without one).
/// Details and download are open to any signed-in user; delete is for the uploader only (others get 404).
/// File endpoints are the documented exception to JSON in and out (Development-Guidelines §7.2, D1 and D2).
/// </summary>
[ApiController]
[Route("api/attachments")]
[Authorize(AuthenticationSchemes = PlatformAuth.SessionScheme)]
public sealed class AttachmentsController : ControllerBase
{
    /// <summary>Upload request limit: 3.5 MiB, a little above the 3 MB file limit so the multipart envelope fits.</summary>
    public const long MaxRequestBytes = 3_670_016;

    /// <summary>Uploads one file (multipart/form-data, field "file"). Returns 201 with the metadata.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [Produces("application/json")]
    [RejectLargerRequests(MaxRequestBytes)]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [ProducesResponseType<AttachmentDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Upload(IFormFile file,
        [FromServices] ICommandHandler<UploadAttachmentCommand, AttachmentDto> handler, CancellationToken ct)
    {
        await using var content = file.OpenReadStream();
        return (await handler.HandleAsync(new UploadAttachmentCommand(content, file.FileName, file.ContentType, file.Length), ct))
            .ToCreated(this);
    }

    /// <summary>The metadata of an attachment. 404 when it is missing or deleted.</summary>
    [HttpGet("{id:guid}")]
    [Produces("application/json")]
    [ProducesResponseType<AttachmentDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid id, [FromServices] IQueryHandler<GetAttachmentQuery, AttachmentDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetAttachmentQuery(id), ct)).ToActionResult(this);

    /// <summary>
    /// Downloads the file (D2): Content-Type is the stored server value, Content-Disposition is always "attachment" (never inline),
    /// and X-Content-Type-Options is nosniff. Failures are problem details. FileStreamResult disposes the stream.
    /// </summary>
    [HttpGet("{id:guid}/content")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Download(Guid id,
        [FromServices] IQueryHandler<GetAttachmentContentQuery, AttachmentContent> handler, CancellationToken ct)
    {
        var result = await handler.HandleAsync(new GetAttachmentContentQuery(id), ct);
        if (result.IsFailure) return ApiResults.ToProblem(result.Error!);

        var (attachment, content) = result.Value;
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(content, attachment.ContentType, attachment.OriginalFileName);
    }

    /// <summary>
    /// Answers 413 (code request.too_large) when Content-Length is above the limit, before the body is read.
    /// Needed because MVC reports a form that fails to read (including Kestrel's own 413) as 400. Runs after authentication,
    /// so a request without a session still gets 401. Bodies without Content-Length are still capped by RequestSizeLimit.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    private sealed class RejectLargerRequestsAttribute(long maxBytes) : Attribute, Microsoft.AspNetCore.Mvc.Filters.IResourceFilter
    {
        public void OnResourceExecuting(Microsoft.AspNetCore.Mvc.Filters.ResourceExecutingContext context)
        {
            if (context.HttpContext.Request.ContentLength is not { } length || length <= maxBytes) return;
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status413PayloadTooLarge, Title = "request.too_large",
                Detail = $"The request is larger than {maxBytes} bytes."
            };
            problem.Extensions["code"] = "request.too_large";
            context.Result = new ObjectResult(problem) { StatusCode = StatusCodes.Status413PayloadTooLarge };
        }

        public void OnResourceExecuted(Microsoft.AspNetCore.Mvc.Filters.ResourceExecutedContext context) { }
    }

    /// <summary>Soft-deletes an attachment. Only the uploader may; anyone else gets the same 404 as for a missing id.</summary>
    [HttpDelete("{id:guid}")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, [FromServices] ICommandHandler<DeleteAttachmentCommand, Unit> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new DeleteAttachmentCommand(id), ct)).ToNoContent(this);
}
