namespace CloudyWing.SecureFileUploadSample.BusinessRecords;

/// <summary>
/// Represents sample business data.
/// </summary>
public sealed class BusinessRecord {
    /// <summary>
    /// Gets or sets the business record identifier.
    /// </summary>
    public required string Id { get; set; }

    /// <summary>
    /// Gets or sets the creator identifier.
    /// </summary>
    public required string CreatorId { get; set; }

    /// <summary>
    /// Gets or sets the title.
    /// </summary>
    public required string Title { get; set; }

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the created time.
    /// </summary>
    public DateTimeOffset CreatedTime { get; set; }

    /// <summary>
    /// Gets or sets the modified time.
    /// </summary>
    public DateTimeOffset? ModifiedTime { get; set; }
}
