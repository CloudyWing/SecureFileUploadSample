namespace CloudyWing.SecureFileUploadSample.Files;

/// <summary>
/// Represents the outcome of a shared upload operation.
/// </summary>
public sealed record FileSaveResult {
    /// <summary>
    /// Gets the saved file metadata when the upload succeeds.
    /// </summary>
    public AttachmentFileSummary? Summary { get; init; }

    /// <summary>
    /// Gets the validation errors when the upload fails.
    /// </summary>
    public IReadOnlyList<string> Errors { get; init; } = [];

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <param name="summary">The saved file metadata.</param>
    /// <returns>The result that carries the saved summary.</returns>
    public static FileSaveResult Success(AttachmentFileSummary summary) {
        return new FileSaveResult { Summary = summary };
    }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="errors">The validation errors.</param>
    /// <returns>The result that carries validation errors.</returns>
    public static FileSaveResult Failed(params string[] errors) {
        return new FileSaveResult { Errors = errors };
    }
}
