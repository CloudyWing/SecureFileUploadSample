using System.ComponentModel.DataAnnotations;
using CloudyWing.SecureFileUploadSample.Files;

namespace CloudyWing.SecureFileUploadSample.BusinessRecords;

/// <summary>
/// Represents a request to update business data with file references.
/// </summary>
public sealed class UpdateBusinessRecordRequest {
    /// <summary>
    /// Gets or sets the title.
    /// </summary>
    [Required(ErrorMessage = "標題為必填。")]
    [StringLength(120, ErrorMessage = "標題不可超過 120 個字。")]
    public required string Title { get; set; }

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    [StringLength(1000, ErrorMessage = "說明不可超過 1000 個字。")]
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets document file identifiers.
    /// </summary>
    [FileReference(Extensions = ".pdf,.docx", MaxSizeKb = 5120)]
    public required IReadOnlyList<string> DocumentFileIds { get; set; } = [];

    /// <summary>
    /// Gets or sets image file identifiers.
    /// </summary>
    [FileReference(Extensions = ".jpg,.jpeg,.png", MaxSizeKb = 2048)]
    public required IReadOnlyList<string> ImageFileIds { get; set; } = [];
}
