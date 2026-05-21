using CloudyWing.SecureFileUploadSample.BusinessRecords;
using CloudyWing.SecureFileUploadSample.Files;
using Microsoft.EntityFrameworkCore;

namespace CloudyWing.SecureFileUploadSample.Data;

/// <summary>
/// Represents the sample database context.
/// </summary>
public sealed class AppDbContext : DbContext {
    /// <summary>
    /// Initializes a new instance of the <see cref="AppDbContext"/> class.
    /// </summary>
    /// <param name="options">The database context options.</param>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {
    }

    /// <summary>
    /// Gets uploaded attachment files.
    /// </summary>
    public DbSet<AttachmentFile> AttachmentFiles => Set<AttachmentFile>();

    /// <summary>
    /// Gets business records.
    /// </summary>
    public DbSet<BusinessRecord> BusinessRecords => Set<BusinessRecord>();

    /// <summary>
    /// Gets business record file references.
    /// </summary>
    public DbSet<BusinessRecordFile> BusinessRecordFiles => Set<BusinessRecordFile>();

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        modelBuilder.Entity<AttachmentFile>(entity => {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasMaxLength(32);
            entity.Property(x => x.CreatorId).HasMaxLength(64).IsRequired();
            entity.Property(x => x.OriginalFileName).HasMaxLength(260).IsRequired();
            entity.Property(x => x.StoredFileName).HasMaxLength(260).IsRequired();
            entity.Property(x => x.StoragePath).HasMaxLength(1024).IsRequired();
            entity.Property(x => x.Extension).HasMaxLength(32).IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(128).IsRequired();
            entity.Property(x => x.HashAlgorithm).HasMaxLength(32).IsRequired();
            entity.Property(x => x.HashValue).HasMaxLength(256).IsRequired();
            entity.Property(x => x.Status).HasConversion<int>();
        });

        modelBuilder.Entity<BusinessRecord>(entity => {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasMaxLength(32);
            entity.Property(x => x.CreatorId).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000);
        });

        modelBuilder.Entity<BusinessRecordFile>(entity => {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasMaxLength(32);
            entity.Property(x => x.BusinessRecordId).HasMaxLength(32).IsRequired();
            entity.Property(x => x.FileId).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Purpose).HasConversion<int>();
            entity.HasIndex(x => new { x.BusinessRecordId, x.FileId, x.Purpose }).IsUnique();
            entity.HasOne<BusinessRecord>()
                .WithMany()
                .HasForeignKey(x => x.BusinessRecordId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<AttachmentFile>()
                .WithMany()
                .HasForeignKey(x => x.FileId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
