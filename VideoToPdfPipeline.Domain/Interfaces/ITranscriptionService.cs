using VideoToPdfPipeline.Domain.Enums;
using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Domain.Interfaces;

/// <summary>
/// Service interface for transcribing audio to text using speech recognition.
/// Validates: Requirements 4.1, 4.2, 4.3, 4.4, 4.5, 4.6, 4.7
/// </summary>
public interface ITranscriptionService
{
    /// <summary>
    /// Initializes the speech recognition model.
    /// </summary>
    /// <param name="modelSize">The size of the Whisper model to load.</param>
    /// <returns>A task representing the asynchronous initialization operation.</returns>
    Task InitializeModelAsync(WhisperModelSize modelSize);

    /// <summary>
    /// Transcribes audio content to text.
    /// </summary>
    /// <param name="audioFilePath">The path to the audio file to transcribe.</param>
    /// <param name="jobId">The unique identifier for the transcription job.</param>
    /// <param name="options">The transcription options.</param>
    /// <returns>A <see cref="TranscriptionResult"/> containing the transcription outcome.</returns>
    Task<TranscriptionResult> TranscribeAsync(
        string audioFilePath,
        Guid jobId,
        TranscriptionOptions options);
}

/// <summary>
/// Represents the result of a transcription operation.
/// </summary>
public sealed class TranscriptionResult
{
    /// <summary>
    /// Gets a value indicating whether the transcription was successful.
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    /// Gets the complete transcribed text.
    /// </summary>
    public string? RawText { get; init; }

    /// <summary>
    /// Gets the list of timestamped transcript segments.
    /// </summary>
    public List<TranscriptSegment>? Segments { get; init; }

    /// <summary>
    /// Gets the detected language of the audio content.
    /// </summary>
    public string? DetectedLanguage { get; init; }

    /// <summary>
    /// Gets the error message if the transcription failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Creates a successful transcription result.
    /// </summary>
    /// <param name="rawText">The complete transcribed text.</param>
    /// <param name="segments">The list of timestamped segments.</param>
    /// <param name="detectedLanguage">The detected language code.</param>
    /// <returns>A successful <see cref="TranscriptionResult"/>.</returns>
    public static TranscriptionResult CreateSuccess(
        string rawText,
        List<TranscriptSegment> segments,
        string detectedLanguage)
    {
        return new TranscriptionResult
        {
            Success = true,
            RawText = rawText,
            Segments = segments,
            DetectedLanguage = detectedLanguage,
            ErrorMessage = null
        };
    }

    /// <summary>
    /// Creates a failed transcription result.
    /// </summary>
    /// <param name="errorMessage">The error message describing why the transcription failed.</param>
    /// <returns>A failed <see cref="TranscriptionResult"/>.</returns>
    public static TranscriptionResult CreateFailure(string errorMessage)
    {
        return new TranscriptionResult
        {
            Success = false,
            RawText = null,
            Segments = null,
            DetectedLanguage = null,
            ErrorMessage = errorMessage
        };
    }
}
