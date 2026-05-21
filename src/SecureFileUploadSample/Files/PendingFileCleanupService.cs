using Microsoft.Extensions.DependencyInjection;

namespace CloudyWing.SecureFileUploadSample.Files;

/// <summary>
/// Cleans uploaded files that were not attached to business data.
/// </summary>
public sealed class PendingFileCleanupService : BackgroundService {
    private readonly IServiceScopeFactory scopeFactory;
    private readonly FileUploadOptions options;

    /// <summary>
    /// Initializes a new instance of the <see cref="PendingFileCleanupService"/> class.
    /// </summary>
    /// <param name="scopeFactory">The service scope factory.</param>
    /// <param name="options">The upload options.</param>
    public PendingFileCleanupService(IServiceScopeFactory scopeFactory, FileUploadOptions options) {
        this.scopeFactory = scopeFactory;
        this.options = options;
    }

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        await CleanOnceAsync(stoppingToken).ConfigureAwait(false);

        using PeriodicTimer timer = new(options.CleanupInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false)) {
            await CleanOnceAsync(stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task CleanOnceAsync(CancellationToken cancellationToken) {
        using IServiceScope scope = scopeFactory.CreateScope();
        IFileService fileService = scope.ServiceProvider.GetRequiredService<IFileService>();
        DateTimeOffset threshold = DateTimeOffset.UtcNow.Subtract(options.PendingRetention);
        await fileService.CleanPendingAsync(threshold, cancellationToken).ConfigureAwait(false);
    }
}
