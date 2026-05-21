namespace CloudyWing.SecureFileUploadSample.Files;

/// <summary>
/// Represents metadata validation rules for file references.
/// </summary>
public sealed class FileReferenceValidationRequest {
    /// <summary>
    /// Gets the file identifiers.
    /// </summary>
    public required IReadOnlyList<string> FileIds { get; init; } = [];

    /// <summary>
    /// Gets the allowed extensions.
    /// </summary>
    public required IReadOnlyCollection<string> Extensions { get; init; } = [];

    /// <summary>
    /// Gets the maximum size in bytes.
    /// </summary>
    public required long MaxSizeBytes { get; init; }

    /// <summary>
    /// Gets a value indicating whether executable-like files are allowed.
    /// </summary>
    public required bool AllowExecutable { get; init; }
}
