using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace VideoToPdfPipeline.Infrastructure.Data;

/// <summary>
/// Design-time factory for creating TranscriptionDbContext instances.
/// This is used by EF Core tools (migrations, etc.) at design time.
/// </summary>
public class TranscriptionDbContextFactory : IDesignTimeDbContextFactory<TranscriptionDbContext>
{
    /// <summary>
    /// Creates a new instance of TranscriptionDbContext for design-time operations.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>A configured TranscriptionDbContext instance.</returns>
    public TranscriptionDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<TranscriptionDbContext>();
        
        // Use a temporary SQLite database for design-time operations
        // The actual connection string will be configured at runtime
        optionsBuilder.UseSqlite("Data Source=transcription.db");
        
        return new TranscriptionDbContext(optionsBuilder.Options);
    }
}
