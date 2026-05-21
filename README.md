# SecureFileUploadSample

ASP.NET Core Web API 範例，示範「共用檔案上傳 API」與「業務資料異動 API」分離的附件處理流程。

對應筆記：[ASP.NET Core Web API 檔案上傳處理方式的實踐探討](https://note.cloudywing.net/backend/ASP.NET%20Core%20Web%20API%20%E6%AA%94%E6%A1%88%E4%B8%8A%E5%82%B3%E8%99%95%E7%90%86%E6%96%B9%E5%BC%8F%E7%9A%84%E5%AF%A6%E8%B8%90%E6%8E%A2%E8%A8%8E)

## 目錄

- [技術重點](#技術重點)
- [設計重點](#設計重點)
- [專案結構](#專案結構)
- [快速開始](#快速開始)
- [附件狀態流轉](#附件狀態流轉)
- [資料表](#資料表)
- [流程](#流程)
- [API 範例](#api-範例)
- [Attribute 驗證範例](#attribute-驗證範例)
- [測試](#測試)
- [Demo 界線](#demo-界線)
- [授權條款](#授權條款)

## 技術重點

- Target Framework：`.NET 10`
- Web API：ASP.NET Core Controller
- 資料庫：EF Core + SQLite in-memory database
- OpenAPI：`Microsoft.AspNetCore.OpenApi 10.0.8`
- 測試：`NUnit 4`
- 專案結構：`src` / `tests`

## 設計重點

- `POST /api/uploads` 使用 `[FromForm]` 接收檔案，只負責儲存檔案與建立附件 metadata。
- 業務資料 API 使用 `[FromBody]`，只接收 `FileId` / `FileIds`，不接收檔案內容。
- 業務 Request 的檔案欄位使用 `FileReferenceAttribute` 驗證附件 metadata。
- 檔案與業務資料透過 `BusinessRecordFiles` 關聯表連接，不將 `FileId` 直接存入業務主表。
- 檔案瀏覽與下載由業務 Controller 提供，不建立通用檔案下載 API。
- 下載時回傳檔案 hash 資訊，並增加下載次數；瀏覽不增加下載次數。
- 背景服務會清理逾期仍未關聯業務資料的暫存附件。

## 專案結構

```text
SecureFileUploadSample/
├── src/SecureFileUploadSample/
│   ├── BusinessRecords/        # 業務資料 Entity、Request、Service
│   ├── Controllers/            # UploadsController、BusinessRecordsController
│   ├── Data/                   # AppDbContext
│   ├── Files/                  # 附件 Entity、FileService、FileReferenceAttribute、清理背景服務
│   ├── Security/               # ICurrentUserService、DemoCurrentUserService
│   ├── Validation/             # ValidationContext 擴充方法
│   ├── wwwroot/                # Demo 前端 (index.html、app.js、styles.css)
│   ├── App_Data/uploads/       # 執行時的檔案儲存區 (不納入版控)
│   └── Program.cs
├── tests/SecureFileUploadSample.Tests/
│   └── UploadApiTests.cs       # WebApplicationFactory 整合測試
└── SecureFileUploadSample.slnx
```

## 快速開始

```powershell
dotnet run --project .\src\SecureFileUploadSample\SecureFileUploadSample.csproj
```

啟動後：

- Demo 前端：`http://localhost:<port>/`
- OpenAPI 文件 (開發環境)：`http://localhost:<port>/openapi/v1.json`

## 附件狀態流轉

```text
                 上傳檔案                    關聯業務資料
   (none)  ──────────────────►  Pending  ──────────────────►  Attached
                                   │                              │
                                   │  超過保留期且無業務關聯       │  解除所有業務關聯
                                   ▼                              ▼
                                Deleted   ◄──────────────────  Pending
```

- `Pending`：已上傳但尚未關聯任何業務資料。預設保留期 1 天，逾期由背景服務刪除。
- `Attached`：至少被一筆業務資料引用。背景清理不會處理此狀態。
- `Deleted`：已由背景清理或手動操作標記刪除，物理檔案同步移除，查詢 API 視同不存在。

## 資料表

### AttachmentFiles

記錄共用上傳 API 建立的附件 metadata。

- `Id`
- `CreatorId`
- `OriginalFileName`
- `StoredFileName`
- `StoragePath`
- `Extension`
- `ContentType`
- `Length`
- `HashAlgorithm`
- `HashValue`
- `IsExecutable`
- `Status`
- `DownloadCount`
- `CreatedTime`
- `ActivatedTime`
- `DeletedTime`

### BusinessRecords

記錄範例用的業務主資料。

- `Id`
- `CreatorId`
- `Title`
- `Description`
- `CreatedTime`
- `ModifiedTime`

### BusinessRecordFiles

記錄業務資料與附件的關聯。

- `Id`
- `BusinessRecordId`
- `FileId`
- `Purpose`
- `SortOrder`
- `CreatedTime`

`BusinessRecordId + FileId + Purpose` 為唯一索引，避免同一附件以相同用途重複關聯到同一筆業務資料。

## 流程

1. 前端呼叫 `POST /api/uploads` 上傳檔案。
2. 後端儲存檔案內容，建立 `AttachmentFiles` 資料，計算 `HashAlgorithm` / `HashValue`，回傳 `FileId`。
3. 前端呼叫 `POST /api/business-records` 或 `PUT /api/business-records/{id}`，只傳遞 `FileId` / `FileIds`。
4. `FileReferenceAttribute` 透過 DI 取得 `IFileService`，查詢資料庫中的附件 metadata。
5. Attribute 依欄位設定驗證副檔名、檔案大小、可執行檔限制、狀態與 `CreatorId`。
6. 業務資料儲存成功後，Service 建立關聯表資料，並將附件狀態改為 `Attached`。
7. 業務 Controller 提供 `view` / `download` 端點，先檢查業務資料與附件關聯，再讀取檔案內容。
8. 背景服務定期清理一天以前仍是 `Pending` 且沒有關聯資料的附件。

## API 範例

### 上傳檔案

```http
POST /api/uploads HTTP/1.1
Content-Type: multipart/form-data

file=<contract.pdf>
```

成功回應會包含 `FileId`、檔名、儲存位置、大小、Content-Type、Hash、狀態與下載次數。

### 建立業務資料

```http
POST /api/business-records HTTP/1.1
Content-Type: application/json

{
  "title": "附件資料異動",
  "description": "業務資料只引用檔案 ID。",
  "documentFileIds": [
    "<pdf-file-id>"
  ],
  "imageFileIds": [
    "<image-file-id>"
  ]
}
```

`documentFileIds` 限制 `.pdf` / `.docx` 且不可超過 `5120 KB`。`imageFileIds` 限制 `.jpg` / `.jpeg` / `.png` 且不可超過 `2048 KB`。

### 更新業務資料

```http
PUT /api/business-records/{id} HTTP/1.1
Content-Type: application/json

{
  "title": "附件資料異動",
  "description": "更新附件關聯。",
  "documentFileIds": [],
  "imageFileIds": [
    "<image-file-id>"
  ]
}
```

被移除且沒有其他關聯資料的附件會回到 `Pending` 狀態。

### 瀏覽附件

```http
GET /api/business-records/{id}/files/{fileId}/view HTTP/1.1
```

此端點回傳 `Content-Disposition: inline`，不增加下載次數。

### 下載附件

```http
GET /api/business-records/{id}/files/{fileId}/download HTTP/1.1
```

此端點回傳 `Content-Disposition: attachment`，增加下載次數，並提供以下 hash 資訊：

- `X-File-Hash-Algorithm`
- `X-File-Hash-Value`
- `Content-Digest`

## Attribute 驗證範例

```csharp
public sealed class CreateBusinessRecordRequest {
    [FileReference(Extensions = ".pdf,.docx", MaxSizeKb = 5120)]
    public required IReadOnlyList<string> DocumentFileIds { get; set; } = [];

    [FileReference(Extensions = ".jpg,.jpeg,.png", MaxSizeKb = 2048)]
    public required IReadOnlyList<string> ImageFileIds { get; set; } = [];
}
```

`FileReferenceAttribute` 透過 `ValidationContext` 建立 Scope，解析 `IFileService` 後查詢附件 metadata：

```csharp
protected override ValidationResult? IsValid(
    object? value,
    ValidationContext validationContext
) {
    using IServiceScope scope = validationContext.CreateScope();
    IFileService service = scope.ServiceProvider.GetRequiredService<IFileService>();
}
```

可設定屬性如下：

| 屬性 | 型別 | 預設值 | 說明 |
| --- | --- | --- | --- |
| `Extensions` | `string?` | `null` | 允許的副檔名清單，以逗號分隔（如 `.pdf,.docx`）。 |
| `MaxSizeKb` | `int` | `int.MaxValue` | 單檔大小上限 (KB)。 |
| `AllowExecutable` | `bool` | `false` | 是否允許副檔名或檔頭判定為可執行檔。 |

## 測試

```powershell
dotnet test .\SecureFileUploadSample.slnx
```

`UploadApiTests` 透過 `WebApplicationFactory<Program>` 啟動整個 Pipeline，覆蓋以下情境：

- 上傳成功與失敗（空檔、超過系統上限）。
- 業務資料建立與更新的附件驗證（不存在、屬於他人、已刪除、大小超限、副檔名不符）。
- 重複 `FileId` 去重後僅建立一筆關聯。
- 下載端點計數遞增、Hash header 與 `Content-Digest`。
- 業務資料未引用的附件無法透過下載端點存取。
- 背景清理對 `Pending` 與 `Attached` 的行為差異。
- OpenAPI 文件含上傳與業務端點。

## Demo 界線

- `CreatorId` 使用固定的 `demo-user`，不實作完整登入流程。
- SQLite in-memory database 會在應用程式停止後消失。
- 檔案內容儲存在 `src/SecureFileUploadSample/App_Data/uploads`，此目錄不納入版本控制。
- 共用上傳 API 不驗證業務欄位的副檔名與大小限制，這些規則由業務 Request 的 Attribute 決定。
- `DownloadCount` 表示下載端點被呼叫的次數，不保證使用者完整下載檔案。
- 真實系統可再加入防毒掃描、隔離區、審核狀態、Claims-based 身份識別與物件儲存權限控管。

## 授權條款

本專案採用 [MIT License](LICENSE.md)。
