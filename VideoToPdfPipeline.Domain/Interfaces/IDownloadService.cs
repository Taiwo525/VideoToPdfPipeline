using VideoToPdfPipeline.Domain.Enums;
using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Domain.Interfaces;

/// <summary>
/// Service interface for downloading video content from various platforms.
/// Validates: Requirements 2.1, 2.2, 2.3, 2.4, 2.5, 2.6
/// </summary>
public interface IDownloadService
{
    /// <summary>
    /// Downloads a video from the specified URL and platform.
    /// </summary>
    /// <param name="videoUrl">The URL of the video to download.</param>
    /// <param name="platform">The platform from which to download the video.</param>
    /// <param name="jobId">The unique identifier for the transcription job.</param>
    /// <returns>A <see cref="DownloadResult"/> containing the download outcome.</returns>
    Task<DownloadResult> DownloadVideoAsync(string videoUrl, VideoPlatform platform, Guid jobId);
}

/// <summary>
/// Represents the result of a video download operation.
/// </summary>
public sealed class DownloadResult
{
    /// <summary>
    /// Gets a value indicating whether the download was successful.
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    /// Gets the file path where the downloaded video is stored.
    /// </summary>
    public string? FilePath { get; init; }

    /// <summary>
    /// Gets the error message if the download failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Gets the metadata information about the downloaded video.
    /// </summary>
    public VideoMetadata? Metadata { get; init; }

    /// <summary>
    /// Creates a successful download result.
    /// </summary>
    /// <param name="filePath">The path to the downloaded video file.</param>
    /// <param name="metadata">The video metadata.</param>
    /// <returns>A successful <see cref="DownloadResult"/>.</returns>
    public static DownloadResult CreateSuccess(string filePath, VideoMetadata metadata)
    {
        return new DownloadResult
        {
            Success = true,
            FilePath = filePath,
            Metadata = metadata,
            ErrorMessage = null
        };
    }

    /// <summary>
    /// Creates a failed download result.
    /// </summary>
    /// <param name="errorMessage">The error message describing why the download failed.</param>
    /// <returns>A failed <see cref="DownloadResult"/>.</returns>
    public static DownloadResult CreateFailure(string errorMessage)
    {
        return new DownloadResult
        {
            Success = false,
            FilePath = null,
            Metadata = null,
            ErrorMessage = errorMessage
        };
    }
}
