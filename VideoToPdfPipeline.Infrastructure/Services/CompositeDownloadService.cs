using Microsoft.Extensions.Logging;
using VideoToPdfPipeline.Domain.Enums;
using VideoToPdfPipeline.Domain.Interfaces;
using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Infrastructure.Services;

/// <summary>
/// Composite service that routes download requests to the appropriate platform-specific service.
/// Routes YouTube URLs to YoutubeDownloadService and other platforms to MultiPlatformDownloadService.
/// Implements retry logic with exponential backoff for transient failures.
/// Validates: Requirements 2.1, 2.2, 2.3, 2.4, 2.5, 9.5
/// </summary>
public class CompositeDownloadService : IDownloadService
{
    private readonly YoutubeDownloadService _youtubeDownloadService;
    private readonly MultiPlatformDownloadService _multiPlatformDownloadService;
    private readonly ILogger<CompositeDownloadService> _logger;
    private readonly int _maxRetries;
    private readonly int _initialDelayMs;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompositeDownloadService"/> class.
    /// </summary>
    /// <param name="youtubeDownloadService">The YouTube-specific download service.</param>
    /// <param name="multiPlatformDownloadService">The multi-platform download service.</param>
    /// <param name="logger">The logger instance for logging operations.</param>
    /// <param name="maxRetries">The maximum number of retry attempts. Defaults to 3.</param>
    /// <param name="initialDelayMs">The initial delay in milliseconds before the first retry. Defaults to 1000ms.</param>
    public CompositeDownloadService(
        YoutubeDownloadService youtubeDownloadService,
        MultiPlatformDownloadService multiPlatformDownloadService,
        ILogger<CompositeDownloadService> logger,
        int maxRetries = 3,
        int initialDelayMs = 1000)
    {
        _youtubeDownloadService = youtubeDownloadService ?? throw new ArgumentNullException(nameof(youtubeDownloadService));
        _multiPlatformDownloadService = multiPlatformDownloadService ?? throw new ArgumentNullException(nameof(multiPlatformDownloadService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _maxRetries = maxRetries > 0 ? maxRetries : 3;
        _initialDelayMs = initialDelayMs > 0 ? initialDelayMs : 1000;

        _logger.LogInformation(
            "CompositeDownloadService initialized with maxRetries={MaxRetries}, initialDelayMs={InitialDelayMs}",
            _maxRetries,
            _initialDelayMs);
    }

    /// <summary>
    /// Downloads a video from the specified URL with automatic routing and retry logic.
    /// Routes YouTube URLs to YoutubeDownloadService and other platforms to MultiPlatformDownloadService.
    /// Implements exponential backoff retry strategy for transient failures.
    /// Validates: Requirements 2.1, 2.2, 2.3, 2.4, 2.5, 9.5
    /// </summary>
    /// <param name="videoUrl">The URL of the video to download.</param>
    /// <param name="platform">The platform from which to download the video.</param>
    /// <param name="jobId">The unique identifier for the transcription job.</param>
    /// <returns>A <see cref="DownloadResult"/> containing the download outcome.</returns>
    public async Task<DownloadResult> DownloadVideoAsync(string videoUrl, VideoPlatform platform, Guid jobId)
    {
        _logger.LogInformation(
            "CompositeDownloadService starting download for job {JobId}, platform {Platform}, URL: {VideoUrl}",
            jobId,
            platform,
            videoUrl);

        // Validate input parameters
        if (string.IsNullOrWhiteSpace(videoUrl))
        {
            var errorMessage = "Video URL cannot be null or empty";
            _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
            return DownloadResult.CreateFailure(errorMessage);
        }

        if (platform == VideoPlatform.Unknown)
        {
            var errorMessage = "Cannot download from unknown platform";
            _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
            return DownloadResult.CreateFailure(errorMessage);
        }

        // Route to appropriate service with retry logic
        try
        {
            var downloadService = GetDownloadService(platform);
            
            _logger.LogInformation(
                "Routing job {JobId} to {ServiceType} for platform {Platform}",
                jobId,
                downloadService.GetType().Name,
                platform);

            return await DownloadWithRetryAsync(downloadService, videoUrl, platform, jobId);
        }
        catch (NotSupportedException ex)
        {
            _logger.LogError(ex, "Platform {Platform} is not supported for job {JobId}", platform, jobId);
            return DownloadResult.CreateFailure(ex.Message);
        }
        catch (Exception ex)
        {
            var errorMessage = $"Unexpected error in CompositeDownloadService: {ex.Message}";
            _logger.LogError(ex, "Unexpected error for job {JobId}", jobId);
            return DownloadResult.CreateFailure(errorMessage);
        }
    }

    /// <summary>
    /// Routes the download request to the appropriate platform-specific service.
    /// Validates: Requirements 2.1, 2.2, 2.3, 9.5
    /// </summary>
    /// <param name="platform">The video platform.</param>
    /// <returns>The appropriate download service for the platform.</returns>
    /// <exception cref="NotSupportedException">Thrown when the platform is not supported.</exception>
    private IDownloadService GetDownloadService(VideoPlatform platform)
    {
        return platform switch
        {
            VideoPlatform.YouTube => _youtubeDownloadService,
            VideoPlatform.Vimeo => _multiPlatformDownloadService,
            VideoPlatform.Dailymotion => _multiPlatformDownloadService,
            VideoPlatform.DirectUrl => _multiPlatformDownloadService,
            VideoPlatform.Unknown => throw new NotSupportedException("Unknown platform is not supported"),
            _ => throw new NotSupportedException($"Platform {platform} is not supported")
        };
    }

    /// <summary>
    /// Downloads a video with retry logic and exponential backoff.
    /// Validates: Requirements 2.4, 2.5
    /// </summary>
    /// <param name="downloadService">The download service to use.</param>
    /// <param name="videoUrl">The video URL to download.</param>
    /// <param name="platform">The video platform.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <returns>A <see cref="DownloadResult"/> containing the download outcome.</returns>
    private async Task<DownloadResult> DownloadWithRetryAsync(
        IDownloadService downloadService,
        string videoUrl,
        VideoPlatform platform,
        Guid jobId)
    {
        int attempt = 0;
        int delayMs = _initialDelayMs;
        DownloadResult? lastResult = null;

        while (attempt < _maxRetries)
        {
            attempt++;

            _logger.LogInformation(
                "Download attempt {Attempt}/{MaxRetries} for job {JobId}",
                attempt,
                _maxRetries,
                jobId);

            try
            {
                var result = await downloadService.DownloadVideoAsync(videoUrl, platform, jobId);

                if (result.Success)
                {
                    _logger.LogInformation(
                        "Download succeeded on attempt {Attempt} for job {JobId}",
                        attempt,
                        jobId);
                    return result;
                }

                lastResult = result;

                // Check if the error is retryable
                if (!IsRetryableError(result.ErrorMessage))
                {
                    _logger.LogWarning(
                        "Download failed with non-retryable error for job {JobId}: {Error}",
                        jobId,
                        result.ErrorMessage);
                    return result;
                }

                // If this was the last attempt, return the failure
                if (attempt >= _maxRetries)
                {
                    _logger.LogError(
                        "Download failed after {MaxRetries} attempts for job {JobId}. Last error: {Error}",
                        _maxRetries,
                        jobId,
                        result.ErrorMessage);
                    return DownloadResult.CreateFailure(
                        $"Download failed after {_maxRetries} attempts. Last error: {result.ErrorMessage}");
                }

                // Wait before retrying with exponential backoff
                _logger.LogInformation(
                    "Download attempt {Attempt} failed for job {JobId}. Retrying in {DelayMs}ms. Error: {Error}",
                    attempt,
                    jobId,
                    delayMs,
                    result.ErrorMessage);

                await Task.Delay(delayMs);
                delayMs *= 2; // Exponential backoff
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Exception during download attempt {Attempt} for job {JobId}",
                    attempt,
                    jobId);

                // If this was the last attempt, return the failure
                if (attempt >= _maxRetries)
                {
                    return DownloadResult.CreateFailure(
                        $"Download failed after {_maxRetries} attempts due to exceptions. Last error: {ex.Message}");
                }

                // Wait before retrying with exponential backoff
                _logger.LogInformation(
                    "Retrying after exception in {DelayMs}ms for job {JobId}",
                    delayMs,
                    jobId);

                await Task.Delay(delayMs);
                delayMs *= 2; // Exponential backoff
            }
        }

        // This should not be reached, but return the last result as a fallback
        return lastResult ?? DownloadResult.CreateFailure(
            $"Download failed after {_maxRetries} attempts with unknown error");
    }

    /// <summary>
    /// Determines if an error is retryable based on the error message.
    /// Network errors and transient failures are retryable.
    /// Permanent errors like "video unavailable" or "private video" are not retryable.
    /// Validates: Requirement 2.4
    /// </summary>
    /// <param name="errorMessage">The error message to analyze.</param>
    /// <returns>True if the error is retryable; otherwise, false.</returns>
    private bool IsRetryableError(string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(errorMessage))
        {
            return true; // Unknown errors are retryable
        }

        var lowerError = errorMessage.ToLowerInvariant();

        // Non-retryable errors (permanent failures)
        var nonRetryablePatterns = new[]
        {
            "private",
            "unavailable",
            "removed",
            "deleted",
            "not found",
            "404",
            "forbidden",
            "403",
            "unsupported",
            "invalid url",
            "invalid format",
            "region-restricted",
            "authentication required"
        };

        foreach (var pattern in nonRetryablePatterns)
        {
            if (lowerError.Contains(pattern))
            {
                _logger.LogDebug(
                    "Error identified as non-retryable due to pattern '{Pattern}': {ErrorMessage}",
                    pattern,
                    errorMessage);
                return false;
            }
        }

        // Retryable errors (transient failures)
        var retryablePatterns = new[]
        {
            "network",
            "connection",
            "timeout",
            "temporary",
            "503",
            "502",
            "500",
            "rate limit",
            "too many requests",
            "429"
        };

        foreach (var pattern in retryablePatterns)
        {
            if (lowerError.Contains(pattern))
            {
                _logger.LogDebug(
                    "Error identified as retryable due to pattern '{Pattern}': {ErrorMessage}",
                    pattern,
                    errorMessage);
                return true;
            }
        }

        // Default to retryable for unknown error types
        _logger.LogDebug(
            "Error type unknown, treating as retryable: {ErrorMessage}",
            errorMessage);
        return true;
    }
}
