using CloudyWing.SecureFileUploadSample.BusinessRecords;
using CloudyWing.SecureFileUploadSample.Files;
using Microsoft.AspNetCore.Mvc;

namespace CloudyWing.SecureFileUploadSample.Controllers;

/// <summary>
/// Provides business data endpoints that validate and reference uploaded files.
/// </summary>
[ApiController]
[Route("api/business-records")]
public sealed class BusinessRecordsController : ControllerBase {
    private readonly IBusinessRecordService businessRecordService;
    private readonly IFileService fileService;

    /// <summary>
    /// Initializes a new instance of the <see cref="BusinessRecordsController"/> class.
    /// </summary>
    /// <param name="businessRecordService">The business record service.</param>
    /// <param name="fileService">The file service.</param>
    public BusinessRecordsController(
        IBusinessRecordService businessRecordService,
        IFileService fileService
    ) {
        this.businessRecordService = businessRecordService;
        this.fileService = fileService;
    }

    /// <summary>
    /// Creates business data with file references.
    /// </summary>
    /// <param name="request">The create request.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The created business data.</returns>
    [HttpPost]
    [Consumes("application/json")]
    public async Task<ActionResult<BusinessRecordSummary>> Create(
        [FromBody] CreateBusinessRecordRequest request,
        CancellationToken cancellationToken
    ) {
        BusinessRecordSummary summary = await businessRecordService
            .CreateAsync(request, cancellationToken)
            .ConfigureAwait(false);

        return CreatedAtAction(nameof(Get), new { id = summary.Id }, summary);
    }

    /// <summary>
    /// Updates business data with file references.
    /// </summary>
    /// <param name="id">The business record identifier.</param>
    /// <param name="request">The update request.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The updated business data.</returns>
    [HttpPut("{id}")]
    [Consumes("application/json")]
    public async Task<ActionResult<BusinessRecordSummary>> Update(
        string id,
        [FromBody] UpdateBusinessRecordRequest request,
        CancellationToken cancellationToken
    ) {
        BusinessRecordSummary? summary = await businessRecordService
            .UpdateAsync(id, request, cancellationToken)
            .ConfigureAwait(false);

        return summary is null ? NotFound() : summary;
    }

    /// <summary>
    /// Gets business data.
    /// </summary>
    /// <param name="id">The business record identifier.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The business data when found.</returns>
    [HttpGet("{id}")]
    public async Task<ActionResult<BusinessRecordSummary>> Get(
        string id,
        CancellationToken cancellationToken
    ) {
        BusinessRecordSummary? summary = await businessRecordService
            .FindAsync(id, cancellationToken)
            .ConfigureAwait(false);

        return summary is null ? NotFound() : summary;
    }

    /// <summary>
    /// Opens an attached file for inline viewing.
    /// </summary>
    /// <param name="id">The business record identifier.</param>
    /// <param name="fileId">The file identifier.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The file stream when found.</returns>
    [HttpGet("{id}/files/{fileId}/view")]
    public async Task<IActionResult> ViewFile(
        string id,
        string fileId,
        CancellationToken cancellationToken
    ) {
        AttachmentFileContent? file = await OpenBusinessFileAsync(id, fileId, cancellationToken)
            .ConfigureAwait(false);

        if (file is null) {
            return NotFound();
        }

        AddFileHashHeaders(file);
        Response.Headers.ContentDisposition = $"inline; filename*=UTF-8''{Uri.EscapeDataString(file.OriginalFileName)}";

        return File(file.Content, file.ContentType);
    }

    /// <summary>
    /// Downloads an attached file.
    /// </summary>
    /// <param name="id">The business record identifier.</param>
    /// <param name="fileId">The file identifier.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The file stream when found.</returns>
    [HttpGet("{id}/files/{fileId}/download")]
    public async Task<IActionResult> DownloadFile(
        string id,
        string fileId,
        CancellationToken cancellationToken
    ) {
        AttachmentFileContent? file = await OpenBusinessFileAsync(id, fileId, cancellationToken)
            .ConfigureAwait(false);

        if (file is null) {
            return NotFound();
        }

        await fileService.IncreaseDownloadCountAsync(fileId, cancellationToken).ConfigureAwait(false);
        AddFileHashHeaders(file);

        return File(file.Content, file.ContentType, file.OriginalFileName);
    }

    private async Task<AttachmentFileContent?> OpenBusinessFileAsync(
        string id,
        string fileId,
        CancellationToken cancellationToken
    ) {
        bool hasFile = await businessRecordService
            .HasFileAsync(id, fileId, cancellationToken)
            .ConfigureAwait(false);

        return hasFile
            ? await fileService.OpenReadAsync(fileId, cancellationToken).ConfigureAwait(false)
            : null;
    }

    private void AddFileHashHeaders(AttachmentFileContent file) {
        Response.Headers["X-File-Hash-Algorithm"] = file.HashAlgorithm;
        Response.Headers["X-File-Hash-Value"] = file.HashValue;

        string? contentDigest = CreateContentDigest(file);
        if (contentDigest is not null) {
            Response.Headers["Content-Digest"] = contentDigest;
        }
    }

    private static string? CreateContentDigest(AttachmentFileContent file) {
        if (!file.HashAlgorithm.Equals(FileHashAlgorithms.Sha256, StringComparison.OrdinalIgnoreCase)) {
            return null;
        }

        try {
            byte[] hashBytes = Convert.FromHexString(file.HashValue);
            return $"sha-256=:{Convert.ToBase64String(hashBytes)}:";
        } catch (FormatException) {
            return null;
        }
    }
}
