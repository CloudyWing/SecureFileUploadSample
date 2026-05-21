using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CloudyWing.SecureFileUploadSample.Data;
using CloudyWing.SecureFileUploadSample.Files;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CloudyWing.SecureFileUploadSample.Tests;

[TestFixture]
internal sealed class UploadApiTests {
    private static readonly byte[] PngBytes = [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00
    ];

    private static readonly byte[] PdfBytes = Encoding.ASCII.GetBytes("%PDF-1.7\nsample");
    private static readonly byte[] ExeBytes = [0x4D, 0x5A, 0x00, 0x00];
    private WebApplicationFactory<Program>? factory;

    [SetUp]
    public void SetUp() {
        factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
    }

    [TearDown]
    public void TearDown() {
        factory?.Dispose();
    }

    [Test]
    public async Task Index_WhenRequested_ReturnsFrontendAsync() {
        HttpClient client = CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/");
        string body = await response.Content.ReadAsStringAsync();

        using (Assert.EnterMultipleScope()) {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("text/html"));
            Assert.That(body, Does.Contain("檔案參照流程"));
            Assert.That(body, Does.Contain("/app.js"));
        }
    }

    [Test]
    public async Task Upload_WhenFileIsAccepted_ReturnsPendingMetadataAsync() {
        HttpClient client = CreateClient();
        using MultipartFormDataContent content = CreateUploadContent(PngBytes, @"..\..\report.png", "image/png");

        using HttpResponseMessage response = await client.PostAsync("/api/uploads", content);
        using JsonDocument document = await ReadJsonDocumentAsync(response);
        JsonElement root = document.RootElement;

        using (Assert.EnterMultipleScope()) {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(root.GetProperty("creatorId").GetString(), Is.EqualTo("demo-user"));
            Assert.That(root.GetProperty("originalFileName").GetString(), Is.EqualTo("report.png"));
            Assert.That(root.GetProperty("storedFileName").GetString(), Does.EndWith(".png"));
            Assert.That(root.GetProperty("storedFileName").GetString(), Does.Not.Contain(".."));
            Assert.That(root.GetProperty("storedFileName").GetString(), Does.Not.Contain("\\"));
            Assert.That(root.GetProperty("contentType").GetString(), Is.EqualTo("image/png"));
            Assert.That(root.GetProperty("hashAlgorithm").GetString(), Is.EqualTo(FileHashAlgorithms.Sha256));
            Assert.That(root.GetProperty("hashValue").GetString(), Has.Length.EqualTo(64));
            Assert.That(root.GetProperty("status").GetString(), Is.EqualTo("Pending"));
            Assert.That(root.GetProperty("downloadCount").GetInt32(), Is.EqualTo(0));
        }
    }

    [Test]
    public async Task CreateBusinessRecord_WhenFileReferencesMatchAttribute_CreatesRelationsAsync() {
        HttpClient client = CreateClient();
        string documentFileId = await UploadFileAsync(client, PdfBytes, "contract.pdf", "application/pdf");
        string imageFileId = await UploadFileAsync(client, PngBytes, "photo.png", "image/png");

        using HttpResponseMessage businessResponse = await client.PostAsJsonAsync("/api/business-records", new {
            title = "附件資料異動",
            description = "業務資料只引用檔案 ID。",
            documentFileIds = new[] { documentFileId },
            imageFileIds = new[] { imageFileId }
        });
        using JsonDocument businessDocument = await ReadJsonDocumentAsync(businessResponse);
        using JsonDocument documentFile = await GetJsonAsync(client, $"/api/uploads/{documentFileId}");
        using JsonDocument imageFile = await GetJsonAsync(client, $"/api/uploads/{imageFileId}");

        using (Assert.EnterMultipleScope()) {
            Assert.That(businessResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(businessDocument.RootElement.GetProperty("title").GetString(), Is.EqualTo("附件資料異動"));
            Assert.That(
                businessDocument.RootElement.GetProperty("documentFileIds")[0].GetString(),
                Is.EqualTo(documentFileId)
            );
            Assert.That(
                businessDocument.RootElement.GetProperty("imageFileIds")[0].GetString(),
                Is.EqualTo(imageFileId)
            );
            Assert.That(documentFile.RootElement.GetProperty("status").GetString(), Is.EqualTo("Attached"));
            Assert.That(imageFile.RootElement.GetProperty("status").GetString(), Is.EqualTo("Attached"));
        }
    }

    [Test]
    public async Task CreateBusinessRecord_WhenDocumentExtensionIsInvalid_ReturnsValidationProblemAsync() {
        HttpClient client = CreateClient();
        string fileId = await UploadFileAsync(client, ExeBytes, "tool.exe", "application/octet-stream");

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/business-records", new {
            title = "不符合欄位規則",
            documentFileIds = new[] { fileId },
            imageFileIds = Array.Empty<string>()
        });
        using JsonDocument document = await ReadJsonDocumentAsync(response);

        AssertValidationProblem(response, document.RootElement, "DocumentFileIds");
    }

    [Test]
    public async Task CreateBusinessRecord_WhenFileIdDoesNotExist_ReturnsValidationProblemAsync() {
        HttpClient client = CreateClient();

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/business-records", new {
            title = "不存在附件",
            documentFileIds = new[] { "missing-file-id" },
            imageFileIds = Array.Empty<string>()
        });
        using JsonDocument document = await ReadJsonDocumentAsync(response);

        AssertValidationProblem(response, document.RootElement, "DocumentFileIds");
    }

    [Test]
    public async Task CreateBusinessRecord_WhenFileBelongsToOtherCreator_ReturnsValidationProblemAsync() {
        HttpClient client = CreateClient();
        string fileId = await UploadFileAsync(client, PdfBytes, "contract.pdf", "application/pdf");
        await ChangeFileCreatorAsync(fileId, "other-user");

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/business-records", new {
            title = "不同建立者附件",
            documentFileIds = new[] { fileId },
            imageFileIds = Array.Empty<string>()
        });
        using JsonDocument document = await ReadJsonDocumentAsync(response);

        AssertValidationProblem(response, document.RootElement, "DocumentFileIds");
    }

    [Test]
    public async Task CreateBusinessRecord_WhenFileIsDeleted_ReturnsValidationProblemAsync() {
        HttpClient client = CreateClient();
        string fileId = await UploadFileAsync(client, PdfBytes, "contract.pdf", "application/pdf");
        await ChangeFileStatusAsync(fileId, AttachmentFileStatus.Deleted);

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/business-records", new {
            title = "已刪除附件",
            documentFileIds = new[] { fileId },
            imageFileIds = Array.Empty<string>()
        });
        using JsonDocument document = await ReadJsonDocumentAsync(response);

        AssertValidationProblem(response, document.RootElement, "DocumentFileIds");
    }

    [Test]
    public async Task CreateBusinessRecord_WhenImageIsTooLarge_ReturnsValidationProblemAsync() {
        HttpClient client = CreateClient();
        byte[] imageBytes = new byte[(2048 * 1024) + 1];
        Array.Fill(imageBytes, (byte)'A');
        string fileId = await UploadFileAsync(client, imageBytes, "large.png", "image/png");

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/business-records", new {
            title = "圖片過大",
            documentFileIds = Array.Empty<string>(),
            imageFileIds = new[] { fileId }
        });
        using JsonDocument document = await ReadJsonDocumentAsync(response);

        AssertValidationProblem(response, document.RootElement, "ImageFileIds");
    }

    [Test]
    public async Task CreateBusinessRecord_WhenFileIdsAreDuplicated_CreatesSingleReferenceAsync() {
        HttpClient client = CreateClient();
        string fileId = await UploadFileAsync(client, PdfBytes, "contract.pdf", "application/pdf");

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/business-records", new {
            title = "重複附件",
            documentFileIds = new[] { fileId, fileId },
            imageFileIds = Array.Empty<string>()
        });
        using JsonDocument document = await ReadJsonDocumentAsync(response);

        using (Assert.EnterMultipleScope()) {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(document.RootElement.GetProperty("documentFileIds").GetArrayLength(), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task Upload_WhenFileIsEmpty_ReturnsValidationProblemAsync() {
        HttpClient client = CreateClient();
        using MultipartFormDataContent content = CreateUploadContent([], "empty.pdf", "application/pdf");

        using HttpResponseMessage response = await client.PostAsync("/api/uploads", content);
        using JsonDocument document = await ReadJsonDocumentAsync(response);

        AssertValidationProblem(response, document.RootElement, "File");
    }

    [Test]
    public async Task Upload_WhenFileExceedsSystemLimit_ReturnsValidationProblemAsync() {
        using WebApplicationFactory<Program> smallLimitFactory = CreateFactory(services => {
            services.RemoveAll<FileUploadOptions>();
            services.AddSingleton(new FileUploadOptions {
                StorageRootPath = Path.Combine(Path.GetTempPath(), $"SecureFileUploadSample-{Guid.NewGuid():N}"),
                MaxUploadSize = 4
            });
        });
        HttpClient client = smallLimitFactory.CreateClient();
        using MultipartFormDataContent content = CreateUploadContent(PdfBytes, "contract.pdf", "application/pdf");

        using HttpResponseMessage response = await client.PostAsync("/api/uploads", content);
        using JsonDocument document = await ReadJsonDocumentAsync(response);

        AssertValidationProblem(response, document.RootElement, "File");
    }

    [Test]
    public async Task DownloadFile_WhenRequested_IncrementsCountAndReturnsHashHeadersAsync() {
        HttpClient client = CreateClient();
        string fileId = await UploadFileAsync(client, PngBytes, "photo.png", "image/png");
        string businessRecordId = await CreateBusinessRecordAsync(client, [], [fileId]);

        using HttpResponseMessage viewResponse = await client.GetAsync(
            $"/api/business-records/{businessRecordId}/files/{fileId}/view"
        );
        using JsonDocument afterViewFile = await GetJsonAsync(client, $"/api/uploads/{fileId}");
        using HttpResponseMessage downloadResponse = await client.GetAsync(
            $"/api/business-records/{businessRecordId}/files/{fileId}/download"
        );
        byte[] downloadedBytes = await downloadResponse.Content.ReadAsByteArrayAsync();
        using JsonDocument afterDownloadFile = await GetJsonAsync(client, $"/api/uploads/{fileId}");
        string expectedHashValue = Convert.ToHexString(SHA256.HashData(PngBytes)).ToLowerInvariant();
        string expectedContentDigest = $"sha-256=:{Convert.ToBase64String(SHA256.HashData(PngBytes))}:";

        using (Assert.EnterMultipleScope()) {
            Assert.That(viewResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(viewResponse.Content.Headers.ContentDisposition?.DispositionType, Is.EqualTo("inline"));
            Assert.That(afterViewFile.RootElement.GetProperty("downloadCount").GetInt32(), Is.EqualTo(0));
            Assert.That(downloadResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(downloadResponse.Content.Headers.ContentDisposition?.DispositionType, Is.EqualTo("attachment"));
            Assert.That(downloadedBytes, Is.EqualTo(PngBytes));
            Assert.That(downloadResponse.Headers.GetValues("X-File-Hash-Algorithm").Single(), Is.EqualTo("SHA-256"));
            Assert.That(downloadResponse.Headers.GetValues("X-File-Hash-Value").Single(), Is.EqualTo(expectedHashValue));
            Assert.That(downloadResponse.Headers.GetValues("Content-Digest").Single(), Is.EqualTo(expectedContentDigest));
            Assert.That(afterDownloadFile.RootElement.GetProperty("downloadCount").GetInt32(), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task DownloadFile_WhenFileIsNotReferencedByBusinessRecord_ReturnsNotFoundAsync() {
        HttpClient client = CreateClient();
        string referencedFileId = await UploadFileAsync(client, PngBytes, "referenced.png", "image/png");
        string otherFileId = await UploadFileAsync(client, PngBytes, "other.png", "image/png");
        string businessRecordId = await CreateBusinessRecordAsync(client, [], [referencedFileId]);

        using HttpResponseMessage response = await client.GetAsync(
            $"/api/business-records/{businessRecordId}/files/{otherFileId}/download"
        );

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task UpdateBusinessRecord_WhenFileIsRemoved_MarksUnreferencedFilePendingAsync() {
        HttpClient client = CreateClient();
        string documentFileId = await UploadFileAsync(client, PdfBytes, "contract.pdf", "application/pdf");
        string imageFileId = await UploadFileAsync(client, PngBytes, "photo.png", "image/png");
        string businessRecordId = await CreateBusinessRecordAsync(client, [documentFileId], [imageFileId]);

        using HttpResponseMessage updateResponse = await client.PutAsJsonAsync($"/api/business-records/{businessRecordId}", new {
            title = "移除文件附件",
            description = "保留圖片附件。",
            documentFileIds = Array.Empty<string>(),
            imageFileIds = new[] { imageFileId }
        });
        using JsonDocument updateDocument = await ReadJsonDocumentAsync(updateResponse);
        using JsonDocument documentFile = await GetJsonAsync(client, $"/api/uploads/{documentFileId}");
        using JsonDocument imageFile = await GetJsonAsync(client, $"/api/uploads/{imageFileId}");

        using (Assert.EnterMultipleScope()) {
            Assert.That(updateResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(updateDocument.RootElement.GetProperty("documentFileIds").GetArrayLength(), Is.EqualTo(0));
            Assert.That(documentFile.RootElement.GetProperty("status").GetString(), Is.EqualTo("Pending"));
            Assert.That(imageFile.RootElement.GetProperty("status").GetString(), Is.EqualTo("Attached"));
        }
    }

    [Test]
    public async Task CleanPending_WhenFileHasNoBusinessReference_RemovesReadableMetadataAsync() {
        HttpClient client = CreateClient();
        string fileId = await UploadFileAsync(client, PdfBytes, "orphan.pdf", "application/pdf");

        using IServiceScope scope = factory?.Services.CreateScope()
            ?? throw new InvalidOperationException("Factory is not initialized.");
        IFileService fileService = scope.ServiceProvider.GetRequiredService<IFileService>();
        int cleanedCount = await fileService.CleanPendingAsync(
            DateTimeOffset.UtcNow.AddSeconds(1),
            CancellationToken.None
        );
        using HttpResponseMessage response = await client.GetAsync($"/api/uploads/{fileId}");

        using (Assert.EnterMultipleScope()) {
            Assert.That(cleanedCount, Is.EqualTo(1));
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        }
    }

    [Test]
    public async Task CleanPending_WhenFileHasBusinessReference_KeepsMetadataAsync() {
        HttpClient client = CreateClient();
        string fileId = await UploadFileAsync(client, PdfBytes, "contract.pdf", "application/pdf");
        await CreateBusinessRecordAsync(client, [fileId], []);

        using IServiceScope scope = factory?.Services.CreateScope()
            ?? throw new InvalidOperationException("Factory is not initialized.");
        IFileService fileService = scope.ServiceProvider.GetRequiredService<IFileService>();
        int cleanedCount = await fileService.CleanPendingAsync(
            DateTimeOffset.UtcNow.AddSeconds(1),
            CancellationToken.None
        );
        using HttpResponseMessage response = await client.GetAsync($"/api/uploads/{fileId}");
        using JsonDocument document = await ReadJsonDocumentAsync(response);

        using (Assert.EnterMultipleScope()) {
            Assert.That(cleanedCount, Is.EqualTo(0));
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(document.RootElement.GetProperty("status").GetString(), Is.EqualTo("Attached"));
        }
    }

    [Test]
    public void FileReferenceAttribute_WhenExecutableIsExplicitlyAllowed_ReturnsNoErrors() {
        using IServiceScope scope = factory?.Services.CreateScope()
            ?? throw new InvalidOperationException("Factory is not initialized.");
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        IFileService fileService = scope.ServiceProvider.GetRequiredService<IFileService>();
        AttachmentFile file = CreateAttachmentFile("installer-id", ".exe", 1024, isExecutable: true);
        db.AttachmentFiles.Add(file);
        db.SaveChanges();

        IReadOnlyList<string> errors = fileService.ValidateReferences(new FileReferenceValidationRequest {
            FileIds = [file.Id],
            Extensions = [".exe"],
            MaxSizeBytes = 2048,
            AllowExecutable = true
        });

        Assert.That(errors, Is.Empty);
    }

    [Test]
    public async Task OpenApiDocument_WhenGenerated_ContainsUploadAndBusinessEndpointsAsync() {
        HttpClient client = CreateClient();

        using JsonDocument document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        JsonElement paths = document.RootElement.GetProperty("paths");
        JsonElement uploadOperation = paths.GetProperty("/api/uploads").GetProperty("post");
        JsonElement createOperation = paths.GetProperty("/api/business-records").GetProperty("post");
        JsonElement downloadOperation = paths
            .GetProperty("/api/business-records/{id}/files/{fileId}/download")
            .GetProperty("get");

        using (Assert.EnterMultipleScope()) {
            Assert.That(uploadOperation.GetProperty("requestBody").GetProperty("content").TryGetProperty(
                "multipart/form-data", out JsonElement _
            ), Is.True);
            Assert.That(createOperation.GetProperty("requestBody").GetProperty("content").TryGetProperty(
                "application/json", out JsonElement _
            ), Is.True);
            Assert.That(downloadOperation.ValueKind, Is.EqualTo(JsonValueKind.Object));
        }
    }

    private HttpClient CreateClient() {
        return factory?.CreateClient() ?? throw new InvalidOperationException("Factory is not initialized.");
    }

    private static WebApplicationFactory<Program> CreateFactory(Action<IServiceCollection> configureTestServices) {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => {
                builder.UseEnvironment("Development");
                builder.ConfigureTestServices(configureTestServices);
            });
    }

    private static MultipartFormDataContent CreateUploadContent(byte[] bytes, string fileName, string contentType) {
        MultipartFormDataContent content = [];
        ByteArrayContent fileContent = new(bytes);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        content.Add(fileContent, "file", fileName);
        return content;
    }

    private static async Task<string> UploadFileAsync(
        HttpClient client,
        byte[] bytes,
        string fileName,
        string contentType
    ) {
        using MultipartFormDataContent content = CreateUploadContent(bytes, fileName, contentType);
        using HttpResponseMessage response = await client.PostAsync("/api/uploads", content);
        using JsonDocument document = await ReadJsonDocumentAsync(response);

        return document.RootElement.GetProperty("id").GetString()
            ?? throw new InvalidOperationException("File id is empty.");
    }

    private static async Task<string> CreateBusinessRecordAsync(
        HttpClient client,
        IReadOnlyList<string> documentFileIds,
        IReadOnlyList<string> imageFileIds
    ) {
        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/business-records", new {
            title = "附件資料異動",
            description = "業務資料只引用檔案 ID。",
            documentFileIds,
            imageFileIds
        });
        using JsonDocument document = await ReadJsonDocumentAsync(response);

        return document.RootElement.GetProperty("id").GetString()
            ?? throw new InvalidOperationException("Business record id is empty.");
    }

    private static async Task<JsonDocument> GetJsonAsync(HttpClient client, string url) {
        using HttpResponseMessage response = await client.GetAsync(url);
        return await ReadJsonDocumentAsync(response);
    }

    private async Task ChangeFileCreatorAsync(string fileId, string creatorId) {
        using IServiceScope scope = factory?.Services.CreateScope()
            ?? throw new InvalidOperationException("Factory is not initialized.");
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        AttachmentFile file = await db.AttachmentFiles
            .SingleAsync(x => x.Id == fileId)
            .ConfigureAwait(false);
        file.CreatorId = creatorId;
        await db.SaveChangesAsync().ConfigureAwait(false);
    }

    private async Task ChangeFileStatusAsync(string fileId, AttachmentFileStatus status) {
        using IServiceScope scope = factory?.Services.CreateScope()
            ?? throw new InvalidOperationException("Factory is not initialized.");
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        AttachmentFile file = await db.AttachmentFiles
            .SingleAsync(x => x.Id == fileId)
            .ConfigureAwait(false);
        file.Status = status;
        file.DeletedTime = status == AttachmentFileStatus.Deleted ? DateTimeOffset.UtcNow : null;
        await db.SaveChangesAsync().ConfigureAwait(false);
    }

    private static async Task<JsonDocument> ReadJsonDocumentAsync(HttpResponseMessage response) {
        JsonDocument? document = await response.Content.ReadFromJsonAsync<JsonDocument>();
        return document ?? throw new InvalidOperationException("Response body is not a JSON document.");
    }

    private static void AssertValidationProblem(
        HttpResponseMessage response,
        JsonElement problemDetails,
        string fieldName
    ) {
        using (Assert.EnterMultipleScope()) {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(problemDetails.GetProperty("status").GetInt32(), Is.EqualTo((int)HttpStatusCode.BadRequest));
            Assert.That(problemDetails.GetProperty("errors").TryGetProperty(fieldName, out JsonElement _), Is.True);
        }
    }

    private static AttachmentFile CreateAttachmentFile(
        string id,
        string extension,
        long length,
        bool isExecutable
    ) {
        return new AttachmentFile {
            Id = id,
            CreatorId = "demo-user",
            OriginalFileName = $"sample{extension}",
            StoredFileName = $"{id}{extension}",
            StoragePath = $"App_Data/uploads/{id}{extension}",
            Extension = extension,
            ContentType = "application/octet-stream",
            Length = length,
            HashAlgorithm = FileHashAlgorithms.Sha256,
            HashValue = new string('0', 64),
            IsExecutable = isExecutable,
            Status = AttachmentFileStatus.Pending,
            DownloadCount = 0,
            CreatedTime = DateTimeOffset.UtcNow
        };
    }
}
