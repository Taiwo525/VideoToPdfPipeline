using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using VideoToPdfPipeline.Domain.Entities;
using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Infrastructure.Data;

/// <summary>
/// Database context for the Video Transcription Application.
/// Manages persistence of transcription jobs and related data.
/// Validates: Requirements 7.1, 7.2, 7.3, 7.4
/// </summary>
public class TranscriptionDbContext : DbContext
{
    /// <summary>
    /// Gets or sets the TranscriptionJobs DbSet.
    /// </summary>
    public DbSet<TranscriptionJob> TranscriptionJobs { get; set; } = null!;

    /// <summary>
    /// Initializes a new instance of the <see cref="TranscriptionDbContext"/> class.
    /// </summary>
    /// <param name="options">The options to be used by the DbContext.</param>
    public TranscriptionDbContext(DbContextOptions<TranscriptionDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Configures the database schema and entity mappings.
    /// </summary>
    /// <param name="modelBuilder">The model builder used to construct the model for this context.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureTranscriptionJob(modelBuilder);
    }

    /// <summary>
    /// Configures SQLite-specific settings for the database context.
    /// </summary>
    /// <param name="optionsBuilder">The options builder used to configure the context.</param>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);

        // SQLite-specific configuration
        if (optionsBuilder.IsConfigured)
        {
            // Enable foreign key constraints (SQLite doesn't enable them by default)
            optionsBuilder.UseSqlite(sqliteOptions =>
            {
                sqliteOptions.CommandTimeout(60); // 60 seconds timeout for long-running queries
            });
        }
    }

    /// <summary>
    /// Configures the TranscriptionJob entity mapping.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    private void ConfigureTranscriptionJob(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<TranscriptionJob>();

        // Table name
        entity.ToTable("TranscriptionJobs");

        // Primary key
        entity.HasKey(e => e.Id);

        // Required properties
        entity.Property(e => e.VideoUrl)
            .IsRequired()
            .HasMaxLength(2048); // URLs can be long

        entity.Property(e => e.Platform)
            .IsRequired()
            .HasConversion<int>(); // Store enum as integer

        entity.Property(e => e.Status)
            .IsRequired()
            .HasConversion<int>(); // Store enum as integer

        entity.Property(e => e.ProgressPercentage)
            .IsRequired()
            .HasDefaultValue(0);

        // Optional string properties with max lengths
        entity.Property(e => e.CurrentStage)
            .HasMaxLength(100);

        entity.Property(e => e.VideoFilePath)
            .HasMaxLength(500);

        entity.Property(e => e.AudioFilePath)
            .HasMaxLength(500);

        entity.Property(e => e.TranscriptFilePath)
            .HasMaxLength(500);

        entity.Property(e => e.PdfFilePath)
            .HasMaxLength(500);

        entity.Property(e => e.ErrorMessage)
            .HasMaxLength(2000);

        entity.Property(e => e.FailureStage)
            .HasMaxLength(100);

        // Timestamp properties
        entity.Property(e => e.CreatedAt)
            .IsRequired();

        entity.Property(e => e.StartedAt);

        entity.Property(e => e.CompletedAt);

        entity.Property(e => e.ExpiresAt);

        // TimeSpan stored as ticks (long)
        entity.Property(e => e.EstimatedTimeRemaining)
            .HasConversion(
                v => v.HasValue ? v.Value.Ticks : (long?)null,
                v => v.HasValue ? TimeSpan.FromTicks(v.Value) : null);

        // Complex properties - JSON serialization for VideoMetadata
        entity.Property(e => e.Metadata)
            .HasConversion(
                v => v == null ? null : JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => string.IsNullOrEmpty(v) ? null : JsonSerializer.Deserialize<VideoMetadata>(v, (JsonSerializerOptions?)null))
            .HasColumnType("TEXT")
            .HasColumnName("MetadataJson");

        // Complex properties - JSON serialization for TranscriptionOptions
        entity.Property(e => e.Options)
            .IsRequired()
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<TranscriptionOptions>(v, (JsonSerializerOptions?)null)!)
            .HasColumnType("TEXT")
            .HasColumnName("OptionsJson");

        // Indexes for performance
        // Requirement 7.1: Track job status - index for status queries
        entity.HasIndex(e => e.Status)
            .HasDatabaseName("IX_TranscriptionJobs_Status");

        // Requirement 7.3: Query jobs by creation time
        entity.HasIndex(e => e.CreatedAt)
            .HasDatabaseName("IX_TranscriptionJobs_CreatedAt");

        // Requirement 6.4: Clean up expired jobs - index for expiration queries
        entity.HasIndex(e => e.ExpiresAt)
            .HasDatabaseName("IX_TranscriptionJobs_ExpiresAt");

        // Composite index for status and creation time (common query pattern)
        entity.HasIndex(e => new { e.Status, e.CreatedAt })
            .HasDatabaseName("IX_TranscriptionJobs_Status_CreatedAt");
    }
}
