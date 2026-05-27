using FFMpegCore;
using FFMpegCore.Enums;
using Microsoft.Extensions.Logging;
using VideoToPdfPipeline.Domain.Enums;
using VideoToPdfPipeline.Domain.Interfaces;

namespace VideoToPdfPipeline.Infrastructure.Services;

/// <summary>
/// Service for extracting audio streams from video files using FFMpegCore.
/// Validates: Requirements 3.1, 3.2, 3.3, 3.4, 3.5
/// </summary>
public class AudioExtractionService : IAudioExtractionService
{
    private readonly ILogger<AudioExtractionService> _logger;
    private readonly string _audioPath;

    // Audio extraction configuration constants
    private const int TargetSampleRate = 16000; // 16kHz - optimal for Whisper
    private const int TargetChannels = 1; // Mono
    private const string AudioCodec = "pcm_s16le"; // PCM 16-bit little-endian

    /// <summary>
    /// Initializes a new instance of the <see cref="AudioExtractionService"/> class.
    /// </summary>
    /// <param name="logger">The logger instance for logging operations.</param>
    /// <param name="audioPath">The directory path where extracted audio files will be stored. Defaults to "downloads/audio".</param>
    public AudioExtractionService(
        ILogger<AudioExtractionService> logger,
        string? audioPath = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _audioPath = audioPath ?? Path.Combine("downloads", "audio");

        // Ensure audio directory exists
        if (!Directory.Exists(_audioPath))
        {
            Directory.CreateDirectory(_audioPath);
            _logger.LogInformation("Created audio directory at {AudioPath}", _audioPath);
        }
    }

    /// <summary>
    /// Extracts audio from a video file and converts it to WAV format (16kHz, mono).
    /// Automatically deletes the original video file after successful extraction.
    /// Validates: Requirements 3.1, 3.2, 3.3, 3.4, 3.5
    /// </summary>
    /// <param name="videoFilePath">The path to the video file.</param>
    /// <param name="jobId">The unique identifier for the transcription job.</param>
    /// <returns>An <see cref="AudioExtractionResult"/> containing the extraction outcome.</returns>
    public async Task<AudioExtractionResult> ExtractAudioAsync(string videoFilePath, Guid jobId)
    {
        _logger.LogInformation(
            "Starting audio extraction for job {JobId} from video file: {VideoFilePath}",
            jobId,
            videoFilePath);

        try
        {
            // Validate input video file exists (Requirement 3.1)
            if (string.IsNullOrWhiteSpace(videoFilePath))
            {
                var errorMessage = "Video file path cannot be null or empty";
                _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                return AudioExtractionResult.CreateFailure(errorMessage);
            }

            if (!File.Exists(videoFilePath))
            {
                var errorMessage = $"Video file not found at path: {videoFilePath}";
                _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                return AudioExtractionResult.CreateFailure(errorMessage);
            }

            _logger.LogInformation(
                "Video file validated. Size: {FileSize} MB for job {JobId}",
                new FileInfo(videoFilePath).Length / (1024.0 * 1024.0),
                jobId);

            // Construct output audio file path (Requirement 3.2 - WAV format)
            var outputFileName = $"{jobId}.wav";
            var outputPath = Path.Combine(_audioPath, outputFileName);

            _logger.LogInformation(
                "Extracting audio to {OutputPath} with configuration: {SampleRate}Hz, {Channels} channel(s), {Format} format for job {JobId}",
                outputPath,
                TargetSampleRate,
                TargetChannels,
                AudioFormat.Wav,
                jobId);

            // Extract audio using FFMpegCore (Requirements 3.1, 3.2, 3.5)
            try
            {
                await FFMpegArguments
                    .FromFileInput(videoFilePath)
                    .OutputToFile(outputPath, overwrite: true, options => options
                        .WithAudioCodec(AudioCodec) // PCM 16-bit for high quality
                        .WithAudioSamplingRate(TargetSampleRate) // 16kHz - Whisper's preferred rate
                        .WithCustomArgument($"-ac {TargetChannels}")) // Mono audio
                    .ProcessAsynchronously();

                _logger.LogInformation(
                    "Audio extraction completed successfully for job {JobId}. Output file: {OutputPath}",
                    jobId,
                    outputPath);
            }
            catch (Exception ex)
            {
                var errorMessage = $"FFMpeg audio extraction failed: {ex.Message}";
                _logger.LogError(ex, "Audio extraction failed for job {JobId}", jobId);
                return AudioExtractionResult.CreateFailure(errorMessage);
            }

            // Validate output audio file was created
            if (!File.Exists(outputPath))
            {
                var errorMessage = "Audio extraction completed but output file was not created";
                _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                return AudioExtractionResult.CreateFailure(errorMessage);
            }

            var audioFileInfo = new FileInfo(outputPath);
            _logger.LogInformation(
                "Audio file created successfully. Size: {FileSize} MB for job {JobId}",
                audioFileInfo.Length / (1024.0 * 1024.0),
                jobId);

            // Delete the original video file to conserve storage (Requirement 3.3)
            try
            {
                _logger.LogInformation(
                    "Deleting original video file: {VideoFilePath} for job {JobId}",
                    videoFilePath,
                    jobId);

                File.Delete(videoFilePath);

                _logger.LogInformation(
                    "Successfully deleted original video file for job {JobId}",
                    jobId);
            }
            catch (Exception ex)
            {
                // Log the error but don't fail the extraction since audio was successfully extracted
                _logger.LogWarning(
                    ex,
                    "Failed to delete original video file {VideoFilePath} for job {JobId}. Manual cleanup may be required.",
                    videoFilePath,
                    jobId);
            }

            // Return successful result (Requirement 3.5 - preserve audio quality)
            return AudioExtractionResult.CreateSuccess(
                audioFilePath: outputPath,
                format: AudioFormat.Wav,
                sampleRate: TargetSampleRate,
                channels: TargetChannels);
        }
        catch (UnauthorizedAccessException ex)
        {
            var errorMessage = $"Access denied to file system: {ex.Message}";
            _logger.LogError(ex, "Access denied error for job {JobId}", jobId);
            return AudioExtractionResult.CreateFailure(errorMessage);
        }
        catch (IOException ex)
        {
            var errorMessage = $"File system error occurred: {ex.Message}";
            _logger.LogError(ex, "File system error for job {JobId}", jobId);
            return AudioExtractionResult.CreateFailure(errorMessage);
        }
        catch (Exception ex)
        {
            // Catch-all for unexpected errors (Requirement 3.4)
            var errorMessage = $"Unexpected error during audio extraction: {ex.Message}";
            _logger.LogError(ex, "Unexpected error for job {JobId}", jobId);
            return AudioExtractionResult.CreateFailure(errorMessage);
        }
    }
}
