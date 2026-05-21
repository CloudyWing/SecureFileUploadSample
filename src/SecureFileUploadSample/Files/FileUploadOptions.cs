namespace CloudyWing.SecureFileUploadSample.Files;

/// <summary>
/// Represents system-level upload options.
/// </summary>
public sealed class FileUploadOptions {
    /// <summary>
    /// Gets or sets the storage root path.
    /// </summary>
    public required string StorageRootPath { get; init; }

    /// <summary>
    /// Gets or sets the maximum upload size for the shared upload entry point.
    /// </summary>
    public long MaxUploadSize { get; init; } = 100L * 1024L * 1024L;

    /// <summary>
    /// Gets or sets the hash algorithm used by the demo.
    /// </summary>
    public string HashAlgorithm { get; init; } = FileHashAlgorithms.Sha256;

    /// <summary>
    /// Gets or sets the pending file retention period.
    /// </summary>
    public TimeSpan PendingRetention { get; init; } = TimeSpan.FromDays(1);

    /// <summary>
    /// Gets or sets the pending file cleanup interval.
    /// </summary>
    public TimeSpan CleanupInterval { get; init; } = TimeSpan.FromHours(1);
}
