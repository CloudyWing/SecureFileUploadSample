using System.Data.Common;
using System.Text.Json.Serialization;
using CloudyWing.SecureFileUploadSample.BusinessRecords;
using CloudyWing.SecureFileUploadSample.Data;
using CloudyWing.SecureFileUploadSample.Files;
using CloudyWing.SecureFileUploadSample.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
string databaseName = $"SecureFileUploadSample-{Guid.NewGuid():N}";
string connectionString = $"Data Source={databaseName};Mode=Memory;Cache=Shared";
SqliteConnection keepAliveConnection = new(connectionString);
keepAliveConnection.Open();

builder.Services.AddSingleton<DbConnection>(keepAliveConnection);
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton(new FileUploadOptions {
    StorageRootPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "uploads")
});
builder.Services.AddScoped<ICurrentUserService, DemoCurrentUserService>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<IBusinessRecordService, BusinessRecordService>();
builder.Services.AddHostedService<PendingFileCleanupService>();
builder.Services.AddOpenApi();

WebApplication app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope()) {
    AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment()) {
    app.MapOpenApi();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthorization();
app.MapControllers();
app.Run();
