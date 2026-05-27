using System.ComponentModel.DataAnnotations;

namespace VideoToPdfPipeline.Configuration;

/// <summary>
/// Configuration settings for file storage paths and limits
/// </summary>
public class StorageSettings
{
    /// <summary>
    /// Base path for all storage operations
    /// </summary>
    [Required]
    public string BasePath { get; set; } = "./storage";

    /// <summary>
    /// Path for storing downloaded video files
    /// </summary>
    [Required]
    public string VideoPath { get; set; } = "./storage/videos";

    /// <summary>
    /// Path for storing extracted audio files
    /// </summary>
    [Required]
    public string AudioPath { get; set; } = "./storage/audio";

    /// <summary>
    /// Path for storing transcript files
    /// </summary>
    [Required]
    public string TranscriptPath { get; set; } = "./storage/transcripts";

    /// <summary>
    /// Path for storing generated PDF files
    /// </summary>
    [Required]
    public string PdfPath { get; set; } = "./storage/pdfs";

    /// <summary>
    /// Maximum storage size in gigabytes
    /// </summary>
    [Range(1, 1000)]
    public int MaxStorageSizeGB { get; set; } = 50;
}
