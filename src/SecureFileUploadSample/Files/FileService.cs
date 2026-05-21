using System.Buffers;
using System.Security.Cryptography;
using CloudyWing.SecureFileUploadSample.BusinessRecords;
using CloudyWing.SecureFileUploadSample.Data;
using CloudyWing.SecureFileUploadSample.Security;
using Microsoft.EntityFrameworkCore;

namespace CloudyWing.SecureFileUploadSample.Files;

/// <summary>
/// Stores files on disk and stores metadata in the sample database.
/// </summary>
public sealed class FileService : IFileService {
    private const int BufferSize = 81920;
    private const int SignatureSampleSize = 16;
    private static readonly IReadOnlySet<string> ExecutableExtensions = new HashSet<string>(
        [".bat", ".cmd", ".com", ".exe", ".msi", ".ps1"],
        StringComparer.OrdinalIgnoreCase
    );

    private readonly AppDbContext db;
    private readonly FileUploadOptions options;
    private readonly ICurrentUserService currentUser;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileService"/> class.
    /// </summary>
    /// <param name="db">The application database context.</param>
    /// <param name="options">The upload options.</param>
    /// <param name="currentUser">The current user service.</param>
    public FileService(
        AppDbContext db,
        FileUploadOptions options,
        ICurrentUserService currentUser
    ) {
        this.db = db;
        this.options = options;
        this.currentUser = currentUser;
    }

    /// <inheritdoc/>
    public async Task<FileSaveResult> SaveAsync(IFormFile? file, CancellationToken cancellationToken) {
        if (file is null || file.Length == 0) {
            return FileSaveResult.Failed("請上傳檔案。");
        }

        if (file.Length > options.MaxUploadSize) {
            return FileSaveResult.Failed($"檔案大小不可超過 {options.MaxUploadSize} bytes。");
        }

        string originalFileName = GetSafeFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(originalFileName)) {
            return FileSaveResult.Failed("檔案名稱不可為空。");
        }

        Directory.CreateDirectory(options.StorageRootPath);

        string id = Guid.NewGuid().ToString("N");
        string extension = Path.GetExtension(originalFileName).ToLowerInvariant();
        string storedFileName = $"{id}{extension}";
        string physicalPath = Path.Combine(options.StorageRootPath, storedFileName);
        FileWriteResult writeResult;

        try {
            writeResult = await WriteFileAsync(file, physicalPath, cancellationToken).ConfigureAwait(false);
        } catch {
            TryDeletePhysicalFile(physicalPath);
            throw;
        }

        AttachmentFile attachmentFile = new() {
            Id = id,
            CreatorId = currentUser.CreatorId,
            OriginalFileName = originalFileName,
            StoredFileName = storedFileName,
            StoragePath = ToStoragePath(storedFileName),
            Extension = extension,
            ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                ? "application/octet-stream"
                : file.ContentType,
            Length = writeResult.Length,
            HashAlgorithm = options.HashAlgorithm,
            HashValue = writeResult.HashValue,
            IsExecutable = IsExecutableLike(extension, writeResult.SignatureSample),
            Status = AttachmentFileStatus.Pending,
            DownloadCount = 0,
            CreatedTime = DateTimeOffset.UtcNow
        };

        try {
            db.AttachmentFiles.Add(attachmentFile);
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        } catch {
            TryDeletePhysicalFile(physicalPath);
            throw;
        }

        return FileSaveResult.Success(ToSummary(attachmentFile));
    }

    /// <inheritdoc/>
    public async Task<AttachmentFileSummary?> FindAsync(string id, CancellationToken cancellationToken) {
        AttachmentFile? attachmentFile = await db.AttachmentFiles
            .AsNoTracking()
            .Where(x => x.Id == id
                && x.CreatorId == currentUser.CreatorId
                && x.Status != AttachmentFileStatus.Deleted)
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return attachmentFile is null ? null : ToSummary(attachmentFile);
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> ValidateReferences(FileReferenceValidationRequest request) {
        IReadOnlyList<string> fileIds = request.FileIds
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        Dictionary<string, AttachmentFile> files = db.AttachmentFiles
            .AsNoTracking()
            .Where(x => fileIds.Contains(x.Id))
            .ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        List<string> errors = [];

        foreach (string fileId in fileIds) {
            if (!files.TryGetValue(fileId, out AttachmentFile? file)) {
                errors.Add($"附件 ID {fileId} 不存在。");
                continue;
            }

            AddMetadataErrors(file, request, currentUser.CreatorId, errors);
        }

        return errors;
    }

    /// <inheritdoc/>
    public async Task<AttachmentFileContent?> OpenReadAsync(string id, CancellationToken cancellationToken) {
        AttachmentFile? attachmentFile = await db.AttachmentFiles
            .AsNoTracking()
            .Where(x => x.Id == id
                && x.CreatorId == currentUser.CreatorId
                && x.Status != AttachmentFileStatus.Deleted)
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (attachmentFile is null) {
            return null;
        }

        string physicalPath = GetPhysicalPath(attachmentFile);
        if (!File.Exists(physicalPath)) {
            return null;
        }

        FileStream stream = new(
            physicalPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            BufferSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan
        );

        return new AttachmentFileContent {
            Id = attachmentFile.Id,
            OriginalFileName = attachmentFile.OriginalFileName,
            ContentType = attachmentFile.ContentType,
            HashAlgorithm = attachmentFile.HashAlgorithm,
            HashValue = attachmentFile.HashValue,
            Content = stream
        };
    }

    /// <inheritdoc/>
    public async Task IncreaseDownloadCountAsync(string id, CancellationToken cancellationToken) {
        await db.AttachmentFiles
            .Where(x => x.Id == id
                && x.CreatorId == currentUser.CreatorId
                && x.Status != AttachmentFileStatus.Deleted)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.DownloadCount, x => x.DownloadCount + 1),
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<int> CleanPendingAsync(DateTimeOffset threshold, CancellationToken cancellationToken) {
        List<string> referencedFileIds = await db.BusinessRecordFiles
            .Select(reference => reference.FileId)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        IReadOnlyList<AttachmentFile> pendingFiles = await db.AttachmentFiles
            .Where(file => file.Status == AttachmentFileStatus.Pending
                && !referencedFileIds.Contains(file.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        IReadOnlyList<AttachmentFile> expiredFiles = pendingFiles
            .Where(file => file.CreatedTime < threshold)
            .ToList();

        DateTimeOffset deletedTime = DateTimeOffset.UtcNow;
        foreach (AttachmentFile pendingFile in expiredFiles) {
            DeletePhysicalFile(pendingFile);
            pendingFile.Status = AttachmentFileStatus.Deleted;
            pendingFile.DeletedTime = deletedTime;
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return expiredFiles.Count;
    }

    private static void AddMetadataErrors(
        AttachmentFile file,
        FileReferenceValidationRequest request,
        string creatorId,
        ICollection<string> errors
    ) {
        if (!file.CreatorId.Equals(creatorId, StringComparison.OrdinalIgnoreCase)) {
            errors.Add($"附件 ID {file.Id} 不屬於目前使用者。");
        }

        if (file.Status == AttachmentFileStatus.Deleted) {
            errors.Add($"附件 ID {file.Id} 已刪除。");
        }

        if (request.Extensions.Count > 0 && !request.Extensions.Contains(file.Extension)) {
            errors.Add($"附件 ID {file.Id} 的副檔名 {file.Extension} 不符合允許清單。");
        }

        if (file.Length > request.MaxSizeBytes) {
            errors.Add($"附件 ID {file.Id} 的大小超過 {request.MaxSizeBytes / 1024L} KB。");
        }

        if (!request.AllowExecutable && file.IsExecutable) {
            errors.Add($"附件 ID {file.Id} 不允許使用可執行檔。");
        }
    }

    private static string GetSafeFileName(string submittedFileName) {
        string normalizedFileName = submittedFileName.Replace('\\', '/');
        return Path.GetFileName(normalizedFileName);
    }

    private static bool IsExecutableLike(string extension, byte[] signatureSample) {
        if (ExecutableExtensions.Contains(extension)) {
            return true;
        }

        return signatureSample.Length >= 2
            && ((signatureSample[0] == 0x4D && signatureSample[1] == 0x5A)
                || (signatureSample[0] == 0x5A && signatureSample[1] == 0x4D));
    }

    private static async Task<FileWriteResult> WriteFileAsync(
        IFormFile file,
        string physicalPath,
        CancellationToken cancellationToken
    ) {
        await using Stream input = file.OpenReadStream();
        await using FileStream output = new(
            physicalPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            BufferSize,
            FileOptions.Asynchronous
        );
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        byte[] signatureSample = new byte[SignatureSampleSize];
        int signatureLength = 0;
        long length = 0;

        try {
            int read;
            while ((read = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)
                .ConfigureAwait(false)) > 0) {
                await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                hash.AppendData(buffer.AsSpan(0, read));

                if (signatureLength < signatureSample.Length) {
                    int copyLength = Math.Min(read, signatureSample.Length - signatureLength);
                    buffer.AsSpan(0, copyLength).CopyTo(signatureSample.AsSpan(signatureLength));
                    signatureLength += copyLength;
                }

                length += read;
            }
        } finally {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        return new FileWriteResult(
            length,
            Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant(),
            signatureSample[..signatureLength]
        );
    }

    private static AttachmentFileSummary ToSummary(AttachmentFile file) {
        return new AttachmentFileSummary {
            Id = file.Id,
            CreatorId = file.CreatorId,
            OriginalFileName = file.OriginalFileName,
            StoredFileName = file.StoredFileName,
            StoragePath = file.StoragePath,
            Extension = file.Extension,
            ContentType = file.ContentType,
            Length = file.Length,
            HashAlgorithm = file.HashAlgorithm,
            HashValue = file.HashValue,
            IsExecutable = file.IsExecutable,
            Status = file.Status,
            DownloadCount = file.DownloadCount,
            CreatedTime = file.CreatedTime,
            ActivatedTime = file.ActivatedTime,
            DeletedTime = file.DeletedTime
        };
    }

    private string GetPhysicalPath(AttachmentFile file) {
        return Path.Combine(options.StorageRootPath, file.StoredFileName);
    }

    private void DeletePhysicalFile(AttachmentFile file) {
        string physicalPath = GetPhysicalPath(file);
        if (File.Exists(physicalPath)) {
            File.Delete(physicalPath);
        }
    }

    private static void TryDeletePhysicalFile(string physicalPath) {
        try {
            if (File.Exists(physicalPath)) {
                File.Delete(physicalPath);
            }
        } catch (IOException) {
        } catch (UnauthorizedAccessException) {
        }
    }

    private static string ToStoragePath(string storedFileName) {
        return Path.Combine("App_Data", "uploads", storedFileName).Replace('\\', '/');
    }

    private sealed record FileWriteResult(long Length, string HashValue, byte[] SignatureSample);
}
