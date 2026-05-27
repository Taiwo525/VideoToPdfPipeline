using VideoToPdfPipeline.Domain.Enums;

namespace VideoToPdfPipeline.Domain.Interfaces;

/// <summary>
/// Service interface for extracting audio streams from video files.
/// Validates: Requirements 3.1, 3.2, 3.3, 3.4, 3.5
/// </summary>
public interface IAudioExtractionService
{
    /// <summary>
    /// Extracts audio from a video file and converts it to a format suitable for transcription.
    /// </summary>
    /// <param name="videoFilePath">The path to the video file.</param>
    /// <param name="jobId">The unique identifier for the transcription job.</param>
    /// <returns>An <see cref="AudioExtractionResult"/> containing the extraction outcome.</returns>
    Task<AudioExtractionResult> ExtractAudioAsync(string videoFilePath, Guid jobId);
}

/// <summary>
/// Represents the result of an audio extraction operation.
/// </summary>
public sealed class AudioExtractionResult
{
    /// <summary>
    /// Gets a value indicating whether the audio extraction was successful.
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    /// Gets the file path where the extracted audio is stored.
    /// </summary>
    public string? AudioFilePath { get; init; }

    /// <summary>
    /// Gets the error message if the extraction failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Gets the audio format of the extracted file.
    /// </summary>
    public AudioFormat Format { get; init; }

    /// <summary>
    /// Gets the sample rate of the extracted audio in Hz.
    /// </summary>
    public int SampleRate { get; init; }

    /// <summary>
    /// Gets the number of audio channels (1 for mono, 2 for stereo).
    /// </summary>
    public int Channels { get; init; }

    /// <summary>
    /// Creates a successful audio extraction result.
    /// </summary>
    /// <param name="audioFilePath">The path to the extracted audio file.</param>
    /// <param name="format">The audio format.</param>
    /// <param name="sampleRate">The sample rate in Hz.</param>
    /// <param name="channels">The number of audio channels.</param>
    /// <returns>A successful <see cref="AudioExtractionResult"/>.</returns>
    public static AudioExtractionResult CreateSuccess(
        string audioFilePath,
        AudioFormat format,
        int sampleRate,
        int channels)
    {
        return new AudioExtractionResult
        {
            Success = true,
            AudioFilePath = audioFilePath,
            Format = format,
            SampleRate = sampleRate,
            Channels = channels,
            ErrorMessage = null
        };
    }

    /// <summary>
    /// Creates a failed audio extraction result.
    /// </summary>
    /// <param name="errorMessage">The error message describing why the extraction failed.</param>
    /// <returns>A failed <see cref="AudioExtractionResult"/>.</returns>
    public static AudioExtractionResult CreateFailure(string errorMessage)
    {
        return new AudioExtractionResult
        {
            Success = false,
            AudioFilePath = null,
            Format = AudioFormat.Wav,
            SampleRate = 0,
            Channels = 0,
            ErrorMessage = errorMessage
        };
    }
}
