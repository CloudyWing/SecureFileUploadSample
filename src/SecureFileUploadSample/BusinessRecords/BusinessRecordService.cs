using CloudyWing.SecureFileUploadSample.Data;
using CloudyWing.SecureFileUploadSample.Files;
using CloudyWing.SecureFileUploadSample.Security;
using Microsoft.EntityFrameworkCore;

namespace CloudyWing.SecureFileUploadSample.BusinessRecords;

/// <summary>
/// Stores sample business data and its attachment references.
/// </summary>
public sealed class BusinessRecordService : IBusinessRecordService {
    private readonly AppDbContext db;
    private readonly ICurrentUserService currentUser;

    /// <summary>
    /// Initializes a new instance of the <see cref="BusinessRecordService"/> class.
    /// </summary>
    /// <param name="db">The application database context.</param>
    /// <param name="currentUser">The current user service.</param>
    public BusinessRecordService(AppDbContext db, ICurrentUserService currentUser) {
        this.db = db;
        this.currentUser = currentUser;
    }

    /// <inheritdoc/>
    public async Task<BusinessRecordSummary> CreateAsync(
        CreateBusinessRecordRequest request,
        CancellationToken cancellationToken
    ) {
        ArgumentNullException.ThrowIfNull(request);

        DateTimeOffset createdTime = DateTimeOffset.UtcNow;
        BusinessRecord businessRecord = new() {
            Id = Guid.NewGuid().ToString("N"),
            CreatorId = currentUser.CreatorId,
            Title = request.Title,
            Description = request.Description,
            CreatedTime = createdTime
        };

        db.BusinessRecords.Add(businessRecord);
        AddFileReferences(
            businessRecord.Id,
            BusinessRecordFilePurpose.Document,
            NormalizeFileIds(request.DocumentFileIds),
            createdTime
        );
        AddFileReferences(
            businessRecord.Id,
            BusinessRecordFilePurpose.Image,
            NormalizeFileIds(request.ImageFileIds),
            createdTime
        );
        await MarkFilesAttachedAsync(GetAllFileIds(request), createdTime, cancellationToken).ConfigureAwait(false);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await BuildSummaryAsync(businessRecord, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<BusinessRecordSummary?> UpdateAsync(
        string id,
        UpdateBusinessRecordRequest request,
        CancellationToken cancellationToken
    ) {
        ArgumentNullException.ThrowIfNull(request);

        BusinessRecord? businessRecord = await db.BusinessRecords
            .Where(x => x.Id == id && x.CreatorId == currentUser.CreatorId)
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (businessRecord is null) {
            return null;
        }

        DateTimeOffset modifiedTime = DateTimeOffset.UtcNow;
        IReadOnlyList<string> originalFileIds = await db.BusinessRecordFiles
            .Where(x => x.BusinessRecordId == id)
            .Select(x => x.FileId)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        businessRecord.Title = request.Title;
        businessRecord.Description = request.Description;
        businessRecord.ModifiedTime = modifiedTime;

        await ReplaceFileReferencesAsync(
            id,
            BusinessRecordFilePurpose.Document,
            NormalizeFileIds(request.DocumentFileIds),
            modifiedTime,
            cancellationToken
        ).ConfigureAwait(false);
        await ReplaceFileReferencesAsync(
            id,
            BusinessRecordFilePurpose.Image,
            NormalizeFileIds(request.ImageFileIds),
            modifiedTime,
            cancellationToken
        ).ConfigureAwait(false);

        IReadOnlyList<string> requestedFileIds = GetAllFileIds(request);
        await MarkFilesAttachedAsync(requestedFileIds, modifiedTime, cancellationToken).ConfigureAwait(false);
        await MarkRemovedFilesPendingAsync(id, originalFileIds, requestedFileIds, cancellationToken)
            .ConfigureAwait(false);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await BuildSummaryAsync(businessRecord, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<BusinessRecordSummary?> FindAsync(string id, CancellationToken cancellationToken) {
        BusinessRecord? businessRecord = await db.BusinessRecords
            .AsNoTracking()
            .Where(x => x.Id == id && x.CreatorId == currentUser.CreatorId)
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return businessRecord is null
            ? null
            : await BuildSummaryAsync(businessRecord, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<bool> HasFileAsync(
        string businessRecordId,
        string fileId,
        CancellationToken cancellationToken
    ) {
        return await db.BusinessRecordFiles
            .AsNoTracking()
            .Join(
                db.BusinessRecords.AsNoTracking(),
                businessRecordFile => businessRecordFile.BusinessRecordId,
                businessRecord => businessRecord.Id,
                (businessRecordFile, businessRecord) => new {
                    BusinessRecordFile = businessRecordFile,
                    BusinessRecord = businessRecord
                }
            )
            .AnyAsync(x => x.BusinessRecord.Id == businessRecordId
                && x.BusinessRecord.CreatorId == currentUser.CreatorId
                && x.BusinessRecordFile.FileId == fileId, cancellationToken)
            .ConfigureAwait(false);
    }

    private void AddFileReferences(
        string businessRecordId,
        BusinessRecordFilePurpose purpose,
        IReadOnlyList<string> fileIds,
        DateTimeOffset createdTime
    ) {
        for (int index = 0; index < fileIds.Count; index++) {
            db.BusinessRecordFiles.Add(new BusinessRecordFile {
                Id = Guid.NewGuid().ToString("N"),
                BusinessRecordId = businessRecordId,
                FileId = fileIds[index],
                Purpose = purpose,
                SortOrder = index,
                CreatedTime = createdTime
            });
        }
    }

    private async Task ReplaceFileReferencesAsync(
        string businessRecordId,
        BusinessRecordFilePurpose purpose,
        IReadOnlyList<string> fileIds,
        DateTimeOffset createdTime,
        CancellationToken cancellationToken
    ) {
        IReadOnlyList<BusinessRecordFile> existingReferences = await db.BusinessRecordFiles
            .Where(x => x.BusinessRecordId == businessRecordId && x.Purpose == purpose)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        db.BusinessRecordFiles.RemoveRange(existingReferences);
        AddFileReferences(businessRecordId, purpose, fileIds, createdTime);
    }

    private async Task MarkFilesAttachedAsync(
        IReadOnlyList<string> fileIds,
        DateTimeOffset activatedTime,
        CancellationToken cancellationToken
    ) {
        if (fileIds.Count == 0) {
            return;
        }

        IReadOnlyList<AttachmentFile> files = await db.AttachmentFiles
            .Where(x => fileIds.Contains(x.Id)
                && x.CreatorId == currentUser.CreatorId
                && x.Status != AttachmentFileStatus.Deleted)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (AttachmentFile file in files) {
            file.Status = AttachmentFileStatus.Attached;
            file.ActivatedTime ??= activatedTime;
        }
    }

    private async Task MarkRemovedFilesPendingAsync(
        string businessRecordId,
        IReadOnlyList<string> originalFileIds,
        IReadOnlyList<string> requestedFileIds,
        CancellationToken cancellationToken
    ) {
        IReadOnlyList<string> removedFileIds = originalFileIds
            .Except(requestedFileIds, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (removedFileIds.Count == 0) {
            return;
        }

        IReadOnlyList<string> stillReferencedFileIds = await db.BusinessRecordFiles
            .Where(x => removedFileIds.Contains(x.FileId) && x.BusinessRecordId != businessRecordId)
            .Select(x => x.FileId)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        IReadOnlyList<string> pendingFileIds = removedFileIds
            .Except(stillReferencedFileIds, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (pendingFileIds.Count == 0) {
            return;
        }

        IReadOnlyList<AttachmentFile> files = await db.AttachmentFiles
            .Where(x => pendingFileIds.Contains(x.Id)
                && x.CreatorId == currentUser.CreatorId
                && x.Status == AttachmentFileStatus.Attached)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (AttachmentFile file in files) {
            file.Status = AttachmentFileStatus.Pending;
            file.ActivatedTime = null;
        }
    }

    private async Task<BusinessRecordSummary> BuildSummaryAsync(
        BusinessRecord businessRecord,
        CancellationToken cancellationToken
    ) {
        IReadOnlyList<BusinessRecordFile> references = await db.BusinessRecordFiles
            .AsNoTracking()
            .Where(x => x.BusinessRecordId == businessRecord.Id)
            .OrderBy(x => x.SortOrder)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new BusinessRecordSummary {
            Id = businessRecord.Id,
            CreatorId = businessRecord.CreatorId,
            Title = businessRecord.Title,
            Description = businessRecord.Description,
            DocumentFileIds = references
                .Where(x => x.Purpose == BusinessRecordFilePurpose.Document)
                .Select(x => x.FileId)
                .ToList(),
            ImageFileIds = references
                .Where(x => x.Purpose == BusinessRecordFilePurpose.Image)
                .Select(x => x.FileId)
                .ToList(),
            CreatedTime = businessRecord.CreatedTime,
            ModifiedTime = businessRecord.ModifiedTime
        };
    }

    private static IReadOnlyList<string> NormalizeFileIds(IEnumerable<string> fileIds) {
        return fileIds
            .Where(fileId => !string.IsNullOrWhiteSpace(fileId))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static IReadOnlyList<string> GetAllFileIds(CreateBusinessRecordRequest request) {
        return NormalizeFileIds(request.DocumentFileIds.Concat(request.ImageFileIds));
    }

    private static IReadOnlyList<string> GetAllFileIds(UpdateBusinessRecordRequest request) {
        return NormalizeFileIds(request.DocumentFileIds.Concat(request.ImageFileIds));
    }
}
