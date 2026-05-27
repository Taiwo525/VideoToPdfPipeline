using System.ComponentModel.DataAnnotations;

namespace VideoToPdfPipeline.Configuration;

/// <summary>
/// Configuration settings for video download operations
/// </summary>
public class DownloadSettings
{
    /// <summary>
    /// Maximum number of retry attempts for failed downloads
    /// </summary>
    [Range(0, 10)]
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// Timeout in seconds for download operations
    /// </summary>
    [Range(30, 3600)]
    public int TimeoutSeconds { get; set; } = 300;

    /// <summary>
    /// User agent string to use for HTTP requests
    /// </summary>
    [Required]
    public string UserAgent { get; set; } = "VideoTranscriptionApp/1.0";
}
