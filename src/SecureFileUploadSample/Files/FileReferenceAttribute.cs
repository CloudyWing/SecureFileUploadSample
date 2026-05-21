using System.ComponentModel.DataAnnotations;
using CloudyWing.SecureFileUploadSample.Validation;
using Microsoft.Extensions.DependencyInjection;

namespace CloudyWing.SecureFileUploadSample.Files;

/// <summary>
/// Validates uploaded file identifiers against stored file metadata.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class FileReferenceAttribute : ValidationAttribute {
    /// <summary>
    /// Gets or sets allowed extensions separated by commas.
    /// </summary>
    public string? Extensions { get; set; }

    /// <summary>
    /// Gets or sets the maximum file size in KB.
    /// </summary>
    public int MaxSizeKb { get; set; } = int.MaxValue;

    /// <summary>
    /// Gets or sets a value indicating whether executable-like files are allowed.
    /// </summary>
    public bool AllowExecutable { get; set; }

    /// <inheritdoc/>
    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext
    ) {
        if (value is null) {
            return ValidationResult.Success;
        }

        if (!TryGetFileIds(value, out IReadOnlyList<string> fileIds)) {
            return new ValidationResult(ErrorMessage ?? "附件 ID 格式不正確。");
        }

        if (fileIds.Count == 0) {
            return ValidationResult.Success;
        }

        if (fileIds.Any(string.IsNullOrWhiteSpace)) {
            return new ValidationResult(ErrorMessage ?? "附件 ID 不可為空。");
        }

        using IServiceScope scope = validationContext.CreateScope();
        IFileService service = scope.ServiceProvider.GetRequiredService<IFileService>();
        IReadOnlyList<string> errors = service.ValidateReferences(new FileReferenceValidationRequest {
            FileIds = fileIds,
            Extensions = ParseExtensions(),
            MaxSizeBytes = (long)MaxSizeKb * 1024L,
            AllowExecutable = AllowExecutable
        });

        if (errors.Count == 0) {
            return ValidationResult.Success;
        }

        return new ValidationResult(ErrorMessage ?? string.Join(" ", errors));
    }

    private static bool TryGetFileIds(object value, out IReadOnlyList<string> fileIds) {
        if (value is string singleFileId) {
            fileIds = [singleFileId];
            return true;
        }

        if (value is IEnumerable<string> multipleFileIds) {
            fileIds = multipleFileIds
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            return true;
        }

        fileIds = [];
        return false;
    }

    private IReadOnlyCollection<string> ParseExtensions() {
        if (string.IsNullOrWhiteSpace(Extensions)) {
            return [];
        }

        return Extensions
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(NormalizeExtension)
            .Where(extension => extension.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string NormalizeExtension(string extension) {
        string normalized = extension.Trim().ToLowerInvariant();
        return normalized.StartsWith(".", StringComparison.Ordinal) ? normalized : $".{normalized}";
    }
}
