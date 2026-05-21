namespace CloudyWing.SecureFileUploadSample.BusinessRecords;

/// <summary>
/// Represents a file reference owned by business data.
/// </summary>
public sealed class BusinessRecordFile {
    /// <summary>
    /// Gets or sets the reference identifier.
    /// </summary>
    public required string Id { get; set; }

    /// <summary>
    /// Gets or sets the business record identifier.
    /// </summary>
    public required string BusinessRecordId { get; set; }

    /// <summary>
    /// Gets or sets the attachment file identifier.
    /// </summary>
    public required string FileId { get; set; }

    /// <summary>
    /// Gets or sets the file purpose.
    /// </summary>
    public BusinessRecordFilePurpose Purpose { get; set; }

    /// <summary>
    /// Gets or sets the display sort order.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Gets or sets the created time.
    /// </summary>
    public DateTimeOffset CreatedTime { get; set; }
}
