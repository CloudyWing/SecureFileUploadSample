using CloudyWing.SecureFileUploadSample.Files;
using Microsoft.AspNetCore.Mvc;

namespace CloudyWing.SecureFileUploadSample.Controllers;

/// <summary>
/// Provides the shared file upload endpoint.
/// </summary>
[ApiController]
[Route("api/uploads")]
public sealed class UploadsController : ControllerBase {
    private readonly IFileService fileService;

    /// <summary>
    /// Initializes a new instance of the <see cref="UploadsController"/> class.
    /// </summary>
    /// <param name="fileService">The file service.</param>
    public UploadsController(IFileService fileService) {
        this.fileService = fileService;
    }

    /// <summary>
    /// Uploads a file and returns a file identifier for business data.
    /// </summary>
    /// <param name="request">The upload request.</param>
    /// <param name="cancellationToken">A token that cancels the upload.</param>
    /// <returns>The stored upload summary.</returns>
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<AttachmentFileSummary>> Upload(
        [FromForm] UploadRequest request,
        CancellationToken cancellationToken
    ) {
        FileSaveResult result = await fileService.SaveAsync(request.File, cancellationToken)
            .ConfigureAwait(false);

        if (result.Summary is { } summary) {
            return CreatedAtAction(nameof(Get), new { id = summary.Id }, summary);
        }

        return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> {
            [nameof(UploadRequest.File)] = [.. result.Errors]
        }) {
            Status = StatusCodes.Status400BadRequest,
            Title = "檔案上傳驗證失敗。"
        });
    }

    /// <summary>
    /// Gets upload metadata.
    /// </summary>
    /// <param name="id">The upload identifier.</param>
    /// <returns>The upload metadata when found.</returns>
    [HttpGet("{id}")]
    public async Task<ActionResult<AttachmentFileSummary>> Get(string id, CancellationToken cancellationToken) {
        AttachmentFileSummary? summary = await fileService.FindAsync(id, cancellationToken).ConfigureAwait(false);
        return summary is null ? NotFound() : summary;
    }
}
