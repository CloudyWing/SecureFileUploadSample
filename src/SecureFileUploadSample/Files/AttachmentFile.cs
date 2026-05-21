namespace CloudyWing.SecureFileUploadSample.Files;

/// <summary>
/// Represents a persisted attachment file record.
/// </summary>
public sealed class AttachmentFile {
    /// <summary>
    /// Gets or sets the file identifier.
    /// </summary>
    public required string Id { get; set; }

    /// <summary>
    /// Gets or sets the user that uploaded the file.
    /// </summary>
    public required string CreatorId { get; set; }

    /// <summary>
    /// Gets or sets the original file name.
    /// </summary>
    public required string OriginalFileName { get; set; }

    /// <summary>
    /// Gets or sets the generated storage file name.
    /// </summary>
    public required string StoredFileName { get; set; }

    /// <summary>
    /// Gets or sets the storage location.
    /// </summary>
    public required string StoragePath { get; set; }

    /// <summary>
    /// Gets or sets the file extension.
    /// </summary>
    public required string Extension { get; set; }

    /// <summary>
    /// Gets or sets the content type.
    /// </summary>
    public required string ContentType { get; set; }

    /// <summary>
    /// Gets or sets the file length in bytes.
    /// </summary>
    public long Length { get; set; }

    /// <summary>
    /// Gets or sets the hash algorithm name.
    /// </summary>
    public required string HashAlgorithm { get; set; }

    /// <summary>
    /// Gets or sets the hash value.
    /// </summary>
    public required string HashValue { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the file looks executable.
    /// </summary>
    public bool IsExecutable { get; set; }

    /// <summary>
    /// Gets or sets the file status.
    /// </summary>
    public AttachmentFileStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the download request count.
    /// </summary>
    public int DownloadCount { get; set; }

    /// <summary>
    /// Gets or sets the created time.
    /// </summary>
    public DateTimeOffset CreatedTime { get; set; }

    /// <summary>
    /// Gets or sets the activated time.
    /// </summary>
    public DateTimeOffset? ActivatedTime { get; set; }

    /// <summary>
    /// Gets or sets the deleted time.
    /// </summary>
    public DateTimeOffset? DeletedTime { get; set; }
}
