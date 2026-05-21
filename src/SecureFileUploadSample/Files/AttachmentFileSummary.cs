namespace CloudyWing.SecureFileUploadSample.Files;

/// <summary>
/// Represents attachment file metadata returned by the API.
/// </summary>
public sealed class AttachmentFileSummary {
    /// <summary>
    /// Gets the file identifier.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Gets the uploader identifier.
    /// </summary>
    public required string CreatorId { get; init; }

    /// <summary>
    /// Gets the original file name.
    /// </summary>
    public required string OriginalFileName { get; init; }

    /// <summary>
    /// Gets the generated storage file name.
    /// </summary>
    public required string StoredFileName { get; init; }

    /// <summary>
    /// Gets the storage location.
    /// </summary>
    public required string StoragePath { get; init; }

    /// <summary>
    /// Gets the file extension.
    /// </summary>
    public required string Extension { get; init; }

    /// <summary>
    /// Gets the content type.
    /// </summary>
    public required string ContentType { get; init; }

    /// <summary>
    /// Gets the file length in bytes.
    /// </summary>
    public required long Length { get; init; }

    /// <summary>
    /// Gets the hash algorithm name.
    /// </summary>
    public required string HashAlgorithm { get; init; }

    /// <summary>
    /// Gets the hash value.
    /// </summary>
    public required string HashValue { get; init; }

    /// <summary>
    /// Gets a value indicating whether the file looks executable.
    /// </summary>
    public required bool IsExecutable { get; init; }

    /// <summary>
    /// Gets the file status.
    /// </summary>
    public required AttachmentFileStatus Status { get; init; }

    /// <summary>
    /// Gets the download request count.
    /// </summary>
    public required int DownloadCount { get; init; }

    /// <summary>
    /// Gets the created time.
    /// </summary>
    public required DateTimeOffset CreatedTime { get; init; }

    /// <summary>
    /// Gets the activated time.
    /// </summary>
    public DateTimeOffset? ActivatedTime { get; init; }

    /// <summary>
    /// Gets the deleted time.
    /// </summary>
    public DateTimeOffset? DeletedTime { get; init; }
}
