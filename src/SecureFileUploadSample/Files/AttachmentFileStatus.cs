namespace CloudyWing.SecureFileUploadSample.Files;

/// <summary>
/// Represents the lifecycle status of an attachment file.
/// </summary>
public enum AttachmentFileStatus {
    /// <summary>
    /// Indicates that the file is uploaded but not attached to business data.
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Indicates that the file is attached to business data.
    /// </summary>
    Attached = 1,

    /// <summary>
    /// Indicates that the file is deleted or unavailable.
    /// </summary>
    Deleted = 2
}
