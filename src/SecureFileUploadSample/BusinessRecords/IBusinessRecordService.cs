namespace CloudyWing.SecureFileUploadSample.BusinessRecords;

/// <summary>
/// Manages sample business data and file references.
/// </summary>
public interface IBusinessRecordService {
    /// <summary>
    /// Creates business data and file references.
    /// </summary>
    /// <param name="request">The create request.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The created business data.</returns>
    Task<BusinessRecordSummary> CreateAsync(
        CreateBusinessRecordRequest request,
        CancellationToken cancellationToken
    );

    /// <summary>
    /// Updates business data and file references.
    /// </summary>
    /// <param name="id">The business record identifier.</param>
    /// <param name="request">The update request.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The updated business data when found.</returns>
    Task<BusinessRecordSummary?> UpdateAsync(
        string id,
        UpdateBusinessRecordRequest request,
        CancellationToken cancellationToken
    );

    /// <summary>
    /// Finds business data.
    /// </summary>
    /// <param name="id">The business record identifier.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The business data when found.</returns>
    Task<BusinessRecordSummary?> FindAsync(string id, CancellationToken cancellationToken);

    /// <summary>
    /// Gets a value indicating whether a file belongs to business data.
    /// </summary>
    /// <param name="businessRecordId">The business record identifier.</param>
    /// <param name="fileId">The file identifier.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns><see langword="true"/> when the file belongs to the business data.</returns>
    Task<bool> HasFileAsync(
        string businessRecordId,
        string fileId,
        CancellationToken cancellationToken
    );
}
