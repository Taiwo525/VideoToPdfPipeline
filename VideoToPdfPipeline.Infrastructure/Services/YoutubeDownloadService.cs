using Microsoft.Extensions.Logging;
using VideoToPdfPipeline.Domain.Enums;
using VideoToPdfPipeline.Domain.Interfaces;
using VideoToPdfPipeline.Domain.ValueObjects;
using YoutubeExplode;
using YoutubeExplode.Videos.Streams;

namespace VideoToPdfPipeline.Infrastructure.Services;

/// <summary>
/// Service for downloading videos from YouTube using YoutubeExplode.
/// Validates: Requirements 2.1, 2.6, 8.1
/// </summary>
public class YoutubeDownloadService : IDownloadService
{
    private readonly YoutubeClient _youtubeClient;
    private readonly ILogger<YoutubeDownloadService> _logger;
    private readonly string _downloadPath;

    /// <summary>
    /// Initializes a new instance of the <see cref="YoutubeDownloadService"/> class.
    /// </summary>
    /// <param name="logger">The logger instance for logging operations.</param>
    /// <param name="downloadPath">The directory path where videos will be downloaded. Defaults to "downloads/videos".</param>
    public YoutubeDownloadService(
        ILogger<YoutubeDownloadService> logger,
        string? downloadPath = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _youtubeClient = new YoutubeClient();
        _downloadPath = downloadPath ?? Path.Combine("downloads", "videos");

        // Ensure download directory exists
        if (!Directory.Exists(_downloadPath))
        {
            Directory.CreateDirectory(_downloadPath);
            _logger.LogInformation("Created download directory at {DownloadPath}", _downloadPath);
        }
    }

    /// <summary>
    /// Downloads a video from YouTube and extracts its metadata.
    /// Validates: Requirements 2.1, 2.6, 8.1
    /// </summary>
    /// <param name="videoUrl">The YouTube video URL.</param>
    /// <param name="platform">The video platform (must be YouTube for this service).</param>
    /// <param name="jobId">The unique identifier for the transcription job.</param>
    /// <returns>A <see cref="DownloadResult"/> containing the download outcome and metadata.</returns>
    public async Task<DownloadResult> DownloadVideoAsync(string videoUrl, VideoPlatform platform, Guid jobId)
    {
        _logger.LogInformation(
            "Starting video download for job {JobId} from URL: {VideoUrl}",
            jobId,
            videoUrl);

        try
        {
            // Validate that this is a YouTube platform request
            if (platform != VideoPlatform.YouTube)
            {
                var errorMessage = $"YoutubeDownloadService only supports YouTube platform. Received: {platform}";
                _logger.LogError(errorMessage);
                return DownloadResult.CreateFailure(errorMessage);
            }

            // Extract video ID from URL
            string videoId;
            try
            {
                videoId = ExtractVideoId(videoUrl);
                _logger.LogDebug("Extracted video ID: {VideoId} for job {JobId}", videoId, jobId);
            }
            catch (ArgumentException ex)
            {
                _logger.LogError(ex, "Failed to extract video ID from URL: {VideoUrl}", videoUrl);
                return DownloadResult.CreateFailure($"Invalid YouTube URL format: {ex.Message}");
            }

            // Fetch video metadata
            _logger.LogInformation("Fetching video metadata for job {JobId}", jobId);
            var video = await _youtubeClient.Videos.GetAsync(videoId);

            // Check if video is available
            if (video == null)
            {
                var errorMessage = "Video not found or is unavailable";
                _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                return DownloadResult.CreateFailure(errorMessage);
            }

            _logger.LogInformation(
                "Retrieved video metadata - Title: {Title}, Duration: {Duration}, Author: {Author}",
                video.Title,
                video.Duration,
                video.Author.ChannelTitle);

            // Get stream manifest
            _logger.LogInformation("Fetching stream manifest for job {JobId}", jobId);
            StreamManifest streamManifest;
            try
            {
                streamManifest = await _youtubeClient.Videos.Streams.GetManifestAsync(videoId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to fetch stream manifest for job {JobId}", jobId);
                return DownloadResult.CreateFailure($"Unable to access video streams: {ex.Message}");
            }

            // Select the best muxed stream (contains both video and audio)
            var streamInfo = streamManifest.GetMuxedStreams()
                .OrderByDescending(s => s.VideoQuality)
                .FirstOrDefault();

            if (streamInfo == null)
            {
                var errorMessage = "No suitable video stream found. Video may be unavailable or private.";
                _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                return DownloadResult.CreateFailure(errorMessage);
            }

            _logger.LogInformation(
                "Selected stream - Quality: {Quality}, Container: {Container}, Size: {Size} MB for job {JobId}",
                streamInfo.VideoQuality,
                streamInfo.Container,
                streamInfo.Size.MegaBytes,
                jobId);

            // Construct file path
            var fileName = $"{jobId}.{streamInfo.Container}";
            var filePath = Path.Combine(_downloadPath, fileName);

            // Download the video with progress reporting
            _logger.LogInformation("Starting download to {FilePath} for job {JobId}", filePath, jobId);

            var progress = new Progress<double>(p =>
            {
                if (p % 0.1 < 0.01) // Log every 10% progress
                {
                    _logger.LogInformation(
                        "Download progress for job {JobId}: {Progress:P0}",
                        jobId,
                        p);
                }
            });

            await _youtubeClient.Videos.Streams.DownloadAsync(streamInfo, filePath, progress);

            _logger.LogInformation(
                "Successfully downloaded video to {FilePath} for job {JobId}",
                filePath,
                jobId);

            // Create metadata object
            var metadata = new VideoMetadata(
                title: video.Title,
                duration: video.Duration ?? TimeSpan.Zero,
                author: video.Author.ChannelTitle,
                uploadDate: video.UploadDate.DateTime);

            _logger.LogInformation(
                "Video download completed successfully for job {JobId}. File size: {FileSize} MB",
                jobId,
                new FileInfo(filePath).Length / (1024.0 * 1024.0));

            return DownloadResult.CreateSuccess(filePath, metadata);
        }
        catch (YoutubeExplode.Exceptions.VideoUnavailableException ex)
        {
            var errorMessage = "Video is unavailable. It may have been removed or made private.";
            _logger.LogError(ex, "{ErrorMessage} Job {JobId}", errorMessage, jobId);
            return DownloadResult.CreateFailure(errorMessage);
        }
        catch (YoutubeExplode.Exceptions.VideoUnplayableException ex)
        {
            var errorMessage = "Video is unplayable. It may be private, deleted, or restricted in your region.";
            _logger.LogError(ex, "{ErrorMessage} Job {JobId}", errorMessage, jobId);
            return DownloadResult.CreateFailure(errorMessage);
        }
        catch (HttpRequestException ex)
        {
            var errorMessage = $"Network error occurred while downloading video: {ex.Message}";
            _logger.LogError(ex, "Network error for job {JobId}", jobId);
            return DownloadResult.CreateFailure(errorMessage);
        }
        catch (IOException ex)
        {
            var errorMessage = $"File system error occurred: {ex.Message}";
            _logger.LogError(ex, "File system error for job {JobId}", jobId);
            return DownloadResult.CreateFailure(errorMessage);
        }
        catch (Exception ex)
        {
            var errorMessage = $"Unexpected error during video download: {ex.Message}";
            _logger.LogError(ex, "Unexpected error for job {JobId}", jobId);
            return DownloadResult.CreateFailure(errorMessage);
        }
    }

    /// <summary>
    /// Extracts the video ID from a YouTube URL.
    /// Supports formats: youtube.com/watch?v=ID and youtu.be/ID
    /// Validates: Requirement 9.1
    /// </summary>
    /// <param name="url">The YouTube video URL.</param>
    /// <returns>The extracted video ID.</returns>
    /// <exception cref="ArgumentException">Thrown when the URL format is invalid.</exception>
    private string ExtractVideoId(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new ArgumentException("URL cannot be null or empty", nameof(url));
        }

        try
        {
            // Use YoutubeExplode's built-in video ID parsing
            var videoId = YoutubeExplode.Videos.VideoId.Parse(url);
            return videoId.Value;
        }
        catch (Exception ex)
        {
            throw new ArgumentException(
                "Invalid YouTube URL format. Expected formats: youtube.com/watch?v=ID or youtu.be/ID",
                nameof(url),
                ex);
        }
    }
}
