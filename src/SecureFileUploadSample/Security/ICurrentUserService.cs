namespace CloudyWing.SecureFileUploadSample.Security;

/// <summary>
/// Provides the current user identity used by the sample.
/// </summary>
public interface ICurrentUserService {
    /// <summary>
    /// Gets the creator identifier.
    /// </summary>
    string CreatorId { get; }
}
