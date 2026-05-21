using System.ComponentModel.DataAnnotations;

namespace CloudyWing.SecureFileUploadSample.Files;

/// <summary>
/// Represents a shared file upload request.
/// </summary>
public sealed class UploadRequest {
    /// <summary>
    /// Gets or sets the uploaded file.
    /// </summary>
    [Required(ErrorMessage = "請選擇檔案。")]
    public IFormFile? File { get; set; }
}
