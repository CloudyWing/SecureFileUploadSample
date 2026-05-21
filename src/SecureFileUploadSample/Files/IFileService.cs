namespace CloudyWing.SecureFileUploadSample.Files;

/// <summary>
/// Manages uploaded files and their metadata.
/// </summary>
public interface IFileService {
    /// <summary>
    /// Saves a shared upload and returns the operation result.
    /// </summary>
    /// <param name="file">The uploaded file.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The save result that carries the saved metadata or validation errors.</returns>
    Task<FileSaveResult> SaveAsync(IFormFile? file, CancellationToken cancellationToken);

    /// <summary>
    /// Finds active metadata for a file.
    /// </summary>
    /// <param name="id">The file identifier.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The file metadata when found.</returns>
    Task<AttachmentFileSummary?> FindAsync(string id, CancellationToken cancellationToken);

    /// <summary>
    /// Validates file references against metadata stored in the database.
    /// </summary>
    /// <param name="request">The validation request.</param>
    /// <returns>The validation error messages.</returns>
    IReadOnlyList<string> ValidateReferences(FileReferenceValidationRequest request);

    /// <summary>
    /// Opens a readable stream for a file.
    /// </summary>
    /// <param name="id">The file identifier.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The readable file content when found.</returns>
    Task<AttachmentFileContent?> OpenReadAsync(string id, CancellationToken cancellationToken);

    /// <summary>
    /// Increases the download request count.
    /// </summary>
    /// <param name="id">The file identifier.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task IncreaseDownloadCountAsync(string id, CancellationToken cancellationToken);

    /// <summary>
    /// Cleans pending files older than a threshold.
    /// </summary>
    /// <param name="threshold">The cleanup threshold.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The cleaned file count.</returns>
    Task<int> CleanPendingAsync(DateTimeOffset threshold, CancellationToken cancellationToken);
}
