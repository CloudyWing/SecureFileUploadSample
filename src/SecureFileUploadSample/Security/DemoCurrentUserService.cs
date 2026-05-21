namespace CloudyWing.SecureFileUploadSample.Security;

/// <summary>
/// Provides a fixed user identity for the demo.
/// </summary>
public sealed class DemoCurrentUserService : ICurrentUserService {
    /// <inheritdoc/>
    public string CreatorId => "demo-user";
}
