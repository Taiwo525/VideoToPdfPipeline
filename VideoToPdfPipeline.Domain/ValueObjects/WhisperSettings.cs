using System.ComponentModel.DataAnnotations;

namespace VideoToPdfPipeline.Domain.ValueObjects;

/// <summary>
/// Configuration settings for Whisper speech transcription
/// </summary>
public class WhisperSettings
{
    /// <summary>
    /// Path where Whisper models are stored
    /// </summary>
    [Required]
    public string ModelPath { get; set; } = "./models/whisper";

    /// <summary>
    /// Default Whisper model size to use (Tiny, Base, Small, Medium, Large)
    /// </summary>
    [Required]
    public string DefaultModelSize { get; set; } = "Base";

    /// <summary>
    /// Whether to use GPU acceleration for transcription
    /// </summary>
    public bool UseGpu { get; set; } = false;
}
