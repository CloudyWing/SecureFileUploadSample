namespace CloudyWing.SecureFileUploadSample.BusinessRecords;

/// <summary>
/// Represents sample business data returned by the API.
/// </summary>
public sealed class BusinessRecordSummary {
    /// <summary>
    /// Gets the business record identifier.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Gets the creator identifier.
    /// </summary>
    public required string CreatorId { get; init; }

    /// <summary>
    /// Gets the title.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Gets the description.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets document file identifiers.
    /// </summary>
    public required IReadOnlyList<string> DocumentFileIds { get; init; } = [];

    /// <summary>
    /// Gets image file identifiers.
    /// </summary>
    public required IReadOnlyList<string> ImageFileIds { get; init; } = [];

    /// <summary>
    /// Gets the created time.
    /// </summary>
    public required DateTimeOffset CreatedTime { get; init; }

    /// <summary>
    /// Gets the modified time.
    /// </summary>
    public DateTimeOffset? ModifiedTime { get; init; }
}
