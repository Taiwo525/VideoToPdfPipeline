using System.ComponentModel.DataAnnotations;
using VideoToPdfPipeline.Domain.Enums;

namespace VideoToPdfPipeline.Application.DTOs;

/// <summary>
/// Data Transfer Object for creating a new transcription job.
/// Validates: Requirements 1.1, 1.3
/// </summary>
public class CreateTranscriptionRequest
{
    /// <summary>
    /// Gets or sets the video URL to transcribe.
    /// Must be a valid URL from a supported platform (YouTube, Vimeo, Dailymotion, or direct video file).
    /// </summary>
    [Required(ErrorMessage = "Video URL is required.")]
    [Url(ErrorMessage = "Video URL must be a valid URL.")]
    [MaxLength(2048, ErrorMessage = "Video URL cannot exceed 2048 characters.")]
    public string VideoUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets optional transcription configuration options.
    /// If null, default options will be used (auto-detect language, include timestamps, Base model).
    /// </summary>
    public TranscriptionOptionsDto? Options { get; set; }
}

/// <summary>
/// Data Transfer Object for transcription configuration options.
/// </summary>
public class TranscriptionOptionsDto
{
    /// <summary>
    /// Gets or sets the preferred language for transcription (e.g., "en", "es", "fr").
    /// If null or empty, the language will be auto-detected.
    /// </summary>
    [StringLength(3, MinimumLength = 2, ErrorMessage = "Language code must be 2-3 characters.")]
    [RegularExpression(@"^[a-zA-Z]{2,3}$", ErrorMessage = "Language code must contain only letters.")]
    public string? PreferredLanguage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to include timestamps in the transcription output.
    /// Default is true.
    /// </summary>
    public bool IncludeTimestamps { get; set; } = true;

    /// <summary>
    /// Gets or sets the Whisper model size to use for transcription.
    /// Default is Base (good balance between speed and accuracy).
    /// </summary>
    public WhisperModelSize ModelSize { get; set; } = WhisperModelSize.Base;
}
