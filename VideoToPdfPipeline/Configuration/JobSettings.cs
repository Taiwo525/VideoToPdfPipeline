using System.ComponentModel.DataAnnotations;

namespace VideoToPdfPipeline.Configuration;

/// <summary>
/// Configuration settings for background job processing
/// </summary>
public class JobSettings
{
    /// <summary>
    /// Maximum number of concurrent transcription jobs
    /// </summary>
    [Range(1, 10)]
    public int MaxConcurrentJobs { get; set; } = 3;

    /// <summary>
    /// Number of days to retain completed jobs before cleanup
    /// </summary>
    [Range(1, 90)]
    public int JobRetentionDays { get; set; } = 7;

    /// <summary>
    /// Interval in hours between automatic cleanup operations
    /// </summary>
    [Range(1, 24)]
    public int CleanupIntervalHours { get; set; } = 6;
}
