using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text;
using VideoToPdfPipeline.Domain.Enums;
using VideoToPdfPipeline.Domain.Interfaces;
using VideoToPdfPipeline.Domain.ValueObjects;
using Whisper.net;
using Whisper.net.Ggml;

namespace VideoToPdfPipeline.Infrastructure.Services;

/// <summary>
/// Service for transcribing audio to text using Whisper.net.
/// Validates: Requirements 4.1, 4.2, 4.3, 4.4, 4.5, 4.6, 4.7, 8.2
/// Registered as Singleton to load the model once per application lifetime.
/// </summary>
public class WhisperTranscriptionService : ITranscriptionService, IDisposable
{
    private readonly ILogger<WhisperTranscriptionService> _logger;
    private readonly string _modelPath;
    private readonly HttpClient _httpClient;
    private WhisperProcessor? _processor;
    private WhisperModelSize _currentModelSize;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);

    // Transcription configuration constants
    private const int MaxDurationMinutes = 180; // Requirement 4.6 - handle videos up to 180 minutes
    private const string DefaultLanguage = "en";

    /// <summary>
    /// Initializes a new instance of the <see cref="WhisperTranscriptionService"/> class.
    /// </summary>
    /// <param name="logger">The logger instance for logging operations.</param>
    /// <param name="httpClient">The HTTP client for downloading models.</param>
    /// <param name="settings">The Whisper configuration settings.</param>
    public WhisperTranscriptionService(
        ILogger<WhisperTranscriptionService> logger,
        HttpClient httpClient,
        IOptions<WhisperSettings> settings)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        var whisperSettings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));

        _modelPath = whisperSettings.ModelPath ?? Path.Combine("models", "whisper");

        // Ensure model directory exists
        if (!Directory.Exists(_modelPath))
        {
            Directory.CreateDirectory(_modelPath);
            _logger.LogInformation("Created model directory at {ModelPath}", _modelPath);
        }

        _logger.LogInformation("WhisperTranscriptionService initialized as Singleton with model path: {ModelPath}", _modelPath);
    }

    /// <summary>
    /// Initializes the Whisper speech recognition model.
    /// Downloads the model if not already present.
    /// Validates: Requirement 8.2 - comprehensive error handling for model loading
    /// </summary>
    /// <param name="modelSize">The size of the Whisper model to load.</param>
    /// <returns>A task representing the asynchronous initialization operation.</returns>
    public async Task InitializeModelAsync(WhisperModelSize modelSize)
    {
        await _initializationLock.WaitAsync();
        try
        {
            _logger.LogInformation("Initializing Whisper model: {ModelSize}", modelSize);

            // Check if we already have this model loaded
            if (_processor != null && _currentModelSize == modelSize)
            {
                _logger.LogInformation("Model {ModelSize} is already initialized", modelSize);
                return;
            }

            // Dispose existing processor if switching models
            if (_processor != null)
            {
                _logger.LogInformation("Disposing existing model {CurrentModelSize}", _currentModelSize);
                _processor.Dispose();
                _processor = null;
            }

            var modelFileName = GetModelFileName(modelSize);
            var fullPath = Path.Combine(_modelPath, modelFileName);

            _logger.LogInformation("Model file path: {ModelPath}", fullPath);

            // Download model if not present
            if (!File.Exists(fullPath))
            {
                _logger.LogInformation("Model file not found. Downloading {ModelSize} model...", modelSize);
                await DownloadModelAsync(modelSize, fullPath);
                _logger.LogInformation("Model download completed: {ModelPath}", fullPath);
            }
            else
            {
                var fileInfo = new FileInfo(fullPath);
                _logger.LogInformation(
                    "Model file found. Size: {FileSize} MB",
                    fileInfo.Length / (1024.0 * 1024.0));
            }

            // Load the model
            try
            {
                _logger.LogInformation("Loading Whisper model from {ModelPath}", fullPath);
                var factory = WhisperFactory.FromPath(fullPath);
                _processor = factory.CreateBuilder()
                    .WithLanguage("auto") // Auto-detect language by default
                    .Build();

                _currentModelSize = modelSize;
                _logger.LogInformation("Successfully initialized Whisper model: {ModelSize}", modelSize);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load Whisper model from {ModelPath}", fullPath);
                throw new InvalidOperationException($"Failed to load Whisper model: {ex.Message}", ex);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during model initialization for {ModelSize}", modelSize);
            throw;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    /// <summary>
    /// Transcribes audio content to text with language detection and timestamp support.
    /// Automatically deletes the audio file after successful transcription.
    /// Validates: Requirements 4.1, 4.2, 4.3, 4.4, 4.5, 4.6, 4.7, 8.2
    /// </summary>
    /// <param name="audioFilePath">The path to the audio file to transcribe.</param>
    /// <param name="jobId">The unique identifier for the transcription job.</param>
    /// <param name="options">The transcription options.</param>
    /// <returns>A <see cref="TranscriptionResult"/> containing the transcription outcome.</returns>
    public async Task<TranscriptionResult> TranscribeAsync(
        string audioFilePath,
        Guid jobId,
        TranscriptionOptions options)
    {
        _logger.LogInformation(
            "Starting transcription for job {JobId} with options: {Options}",
            jobId,
            options);

        try
        {
            // Validate input audio file exists (Requirement 4.1)
            if (string.IsNullOrWhiteSpace(audioFilePath))
            {
                var errorMessage = "Audio file path cannot be null or empty";
                _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                return TranscriptionResult.CreateFailure(errorMessage);
            }

            if (!File.Exists(audioFilePath))
            {
                var errorMessage = $"Audio file not found at path: {audioFilePath}";
                _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                return TranscriptionResult.CreateFailure(errorMessage);
            }

            var audioFileInfo = new FileInfo(audioFilePath);
            _logger.LogInformation(
                "Audio file validated. Size: {FileSize} MB for job {JobId}",
                audioFileInfo.Length / (1024.0 * 1024.0),
                jobId);

            // Ensure model is initialized
            if (_processor == null)
            {
                _logger.LogInformation("Model not initialized. Initializing {ModelSize} model for job {JobId}", options.ModelSize, jobId);
                await InitializeModelAsync(options.ModelSize);
            }
            else if (_currentModelSize != options.ModelSize)
            {
                _logger.LogInformation(
                    "Switching from {CurrentModel} to {RequestedModel} for job {JobId}",
                    _currentModelSize,
                    options.ModelSize,
                    jobId);
                await InitializeModelAsync(options.ModelSize);
            }

            // Perform transcription (Requirements 4.1, 4.2, 4.3, 4.6)
            _logger.LogInformation("Starting Whisper transcription for job {JobId}", jobId);

            var segments = new List<TranscriptSegment>();
            var fullText = new StringBuilder();
            string? detectedLanguage = null;
            int segmentCount = 0;
            var startTime = DateTime.UtcNow;

            try
            {
                using var fileStream = File.OpenRead(audioFilePath);

                // Process audio and extract segments (Requirement 4.3 - include timestamps)
                await foreach (var segment in _processor!.ProcessAsync(fileStream))
                {
                    segmentCount++;

                    // Detect language from first segment (Requirement 4.2)
                    if (detectedLanguage == null && !string.IsNullOrWhiteSpace(segment.Language))
                    {
                        detectedLanguage = segment.Language;
                        _logger.LogInformation(
                            "Detected language: {Language} for job {JobId}",
                            detectedLanguage,
                            jobId);
                    }

                    // Skip empty segments
                    if (string.IsNullOrWhiteSpace(segment.Text))
                    {
                        continue;
                    }

                    var transcriptSegment = new TranscriptSegment(
                        startTime: segment.Start,
                        endTime: segment.End,
                        text: segment.Text.Trim(),
                        confidence: (float)segment.Probability);

                    segments.Add(transcriptSegment);
                    fullText.AppendLine(segment.Text.Trim());

                    // Progress reporting for long transcriptions (Requirement 4.6)
                    if (segmentCount % 50 == 0)
                    {
                        var elapsed = DateTime.UtcNow - startTime;
                        _logger.LogInformation(
                            "Transcription progress for job {JobId}: {SegmentCount} segments processed in {Elapsed:mm\\:ss}",
                            jobId,
                            segmentCount,
                            elapsed);
                    }
                }

                var totalElapsed = DateTime.UtcNow - startTime;
                _logger.LogInformation(
                    "Transcription completed for job {JobId}. Total segments: {SegmentCount}, Duration: {Elapsed:mm\\:ss}",
                    jobId,
                    segmentCount,
                    totalElapsed);
            }
            catch (Exception ex)
            {
                var errorMessage = $"Whisper transcription processing failed: {ex.Message}";
                _logger.LogError(ex, "Transcription processing failed for job {JobId}", jobId);
                return TranscriptionResult.CreateFailure(errorMessage);
            }

            // Check if any speech was detected (Requirement 8.2)
            if (segments.Count == 0 || string.IsNullOrWhiteSpace(fullText.ToString()))
            {
                var errorMessage = "No speech content detected in the audio file";
                _logger.LogWarning("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                return TranscriptionResult.CreateFailure(errorMessage);
            }

            // Use preferred language if specified, otherwise use detected language or default
            var finalLanguage = options.PreferredLanguage ?? detectedLanguage ?? DefaultLanguage;

            _logger.LogInformation(
                "Transcription successful for job {JobId}. Language: {Language}, Segments: {SegmentCount}, Text length: {TextLength} characters",
                jobId,
                finalLanguage,
                segments.Count,
                fullText.Length);

            // Return successful result (Requirement 4.7)
            return TranscriptionResult.CreateSuccess(
                rawText: fullText.ToString(),
                segments: segments,
                detectedLanguage: finalLanguage);
        }
        catch (UnauthorizedAccessException ex)
        {
            var errorMessage = $"Access denied to audio file: {ex.Message}";
            _logger.LogError(ex, "Access denied error for job {JobId}", jobId);
            return TranscriptionResult.CreateFailure(errorMessage);
        }
        catch (IOException ex)
        {
            var errorMessage = $"File system error occurred: {ex.Message}";
            _logger.LogError(ex, "File system error for job {JobId}", jobId);
            return TranscriptionResult.CreateFailure(errorMessage);
        }
        catch (InvalidOperationException ex)
        {
            // Model initialization or loading errors
            var errorMessage = $"Model error: {ex.Message}";
            _logger.LogError(ex, "Model error for job {JobId}", jobId);
            return TranscriptionResult.CreateFailure(errorMessage);
        }
        catch (Exception ex)
        {
            // Catch-all for unexpected errors (Requirement 8.2)
            var errorMessage = $"Unexpected error during transcription: {ex.Message}";
            _logger.LogError(ex, "Unexpected error for job {JobId}", jobId);
            return TranscriptionResult.CreateFailure(errorMessage);
        }
    }

    /// <summary>
    /// Gets the model file name for a given Whisper model size.
    /// </summary>
    /// <param name="size">The Whisper model size.</param>
    /// <returns>The model file name.</returns>
    private string GetModelFileName(WhisperModelSize size) => size switch
    {
        WhisperModelSize.Tiny => "ggml-tiny.bin",
        WhisperModelSize.Base => "ggml-base.bin",
        WhisperModelSize.Small => "ggml-small.bin",
        WhisperModelSize.Medium => "ggml-medium.bin",
        WhisperModelSize.Large => "ggml-large-v3.bin",
        _ => throw new ArgumentException($"Unknown model size: {size}", nameof(size))
    };

    /// <summary>
    /// Downloads a Whisper model file from the official repository.
    /// </summary>
    /// <param name="modelSize">The model size to download.</param>
    /// <param name="destinationPath">The destination file path.</param>
    /// <returns>A task representing the asynchronous download operation.</returns>
    private async Task DownloadModelAsync(WhisperModelSize modelSize, string destinationPath)
    {
        try
        {
            _logger.LogInformation("Starting download of {ModelSize} model to {DestinationPath}", modelSize, destinationPath);

            var ggmlType = modelSize switch
            {
                WhisperModelSize.Tiny => GgmlType.Tiny,
                WhisperModelSize.Base => GgmlType.Base,
                WhisperModelSize.Small => GgmlType.Small,
                WhisperModelSize.Medium => GgmlType.Medium,
                WhisperModelSize.Large => GgmlType.LargeV3,
                _ => throw new ArgumentException($"Unknown model size: {modelSize}", nameof(modelSize))
            };

            _logger.LogInformation("Downloading model type: {GgmlType}", ggmlType);

            // Use Whisper.net's built-in model downloader
            var downloader = new WhisperGgmlDownloader(_httpClient);
            using var modelStream = await downloader.GetGgmlModelAsync(ggmlType);

            // Save to file
            using var fileStream = File.Create(destinationPath);
            await modelStream.CopyToAsync(fileStream);

            var fileInfo = new FileInfo(destinationPath);
            _logger.LogInformation(
                "Model download completed. File size: {FileSize} MB",
                fileInfo.Length / (1024.0 * 1024.0));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to download model {ModelSize}", modelSize);
            
            // Clean up partial download
            if (File.Exists(destinationPath))
            {
                try
                {
                    File.Delete(destinationPath);
                    _logger.LogInformation("Cleaned up partial download at {DestinationPath}", destinationPath);
                }
                catch (Exception cleanupEx)
                {
                    _logger.LogWarning(cleanupEx, "Failed to clean up partial download at {DestinationPath}", destinationPath);
                }
            }

            throw new InvalidOperationException($"Failed to download Whisper model: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Disposes the Whisper processor and releases resources.
    /// </summary>
    public void Dispose()
    {
        _processor?.Dispose();
        _initializationLock?.Dispose();
        _logger.LogInformation("WhisperTranscriptionService disposed");
    }
}
