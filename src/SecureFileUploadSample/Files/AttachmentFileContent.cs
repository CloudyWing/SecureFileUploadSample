namespace CloudyWing.SecureFileUploadSample.Files;

/// <summary>
/// Represents a readable attachment file with metadata.
/// </summary>
public sealed class AttachmentFileContent {
    /// <summary>
    /// Gets the file identifier.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Gets the original file name.
    /// </summary>
    public required string OriginalFileName { get; init; }

    /// <summary>
    /// Gets the content type.
    /// </summary>
    public required string ContentType { get; init; }

    /// <summary>
    /// Gets the hash algorithm name.
    /// </summary>
    public required string HashAlgorithm { get; init; }

    /// <summary>
    /// Gets the hash value.
    /// </summary>
    public required string HashValue { get; init; }

    /// <summary>
    /// Gets the file stream.
    /// </summary>
    public required Stream Content { get; init; }
}
