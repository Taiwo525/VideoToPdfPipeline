using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using VideoToPdfPipeline.Domain.Enums;
using VideoToPdfPipeline.Domain.Interfaces;
using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Infrastructure.Services;

/// <summary>
/// Service for downloading videos from multiple platforms using yt-dlp CLI wrapper.
/// Supports Vimeo, Dailymotion, and direct video URLs.
/// Validates: Requirements 2.2, 2.3, 2.6, 8.3, 9.2, 9.3, 9.4
/// </summary>
public class MultiPlatformDownloadService : IDownloadService
{
    private readonly ILogger<MultiPlatformDownloadService> _logger;
    private readonly string _downloadPath;
    private readonly string _ytDlpPath;

    // Supported video file extensions for direct URLs
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".avi", ".mov", ".mkv", ".webm"
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="MultiPlatformDownloadService"/> class.
    /// </summary>
    /// <param name="logger">The logger instance for logging operations.</param>
    /// <param name="downloadPath">The directory path where videos will be downloaded. Defaults to "downloads/videos".</param>
    /// <param name="ytDlpPath">The path to the yt-dlp executable. Defaults to "yt-dlp".</param>
    public MultiPlatformDownloadService(
        ILogger<MultiPlatformDownloadService> logger,
        string? downloadPath = null,
        string? ytDlpPath = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _downloadPath = downloadPath ?? Path.Combine("downloads", "videos");
        _ytDlpPath = ytDlpPath ?? "yt-dlp";

        // Ensure download directory exists
        if (!Directory.Exists(_downloadPath))
        {
            Directory.CreateDirectory(_downloadPath);
            _logger.LogInformation("Created download directory at {DownloadPath}", _downloadPath);
        }
    }

    /// <summary>
    /// Downloads a video from various platforms using yt-dlp and extracts its metadata.
    /// Validates: Requirements 2.2, 2.3, 2.6, 8.3, 9.2, 9.3, 9.4
    /// </summary>
    /// <param name="videoUrl">The video URL from any supported platform.</param>
    /// <param name="platform">The video platform (Vimeo, Dailymotion, or DirectUrl).</param>
    /// <param name="jobId">The unique identifier for the transcription job.</param>
    /// <returns>A <see cref="DownloadResult"/> containing the download outcome and metadata.</returns>
    public async Task<DownloadResult> DownloadVideoAsync(string videoUrl, VideoPlatform platform, Guid jobId)
    {
        _logger.LogInformation(
            "Starting video download for job {JobId} from platform {Platform}, URL: {VideoUrl}",
            jobId,
            platform,
            videoUrl);

        try
        {
            // Validate platform support
            if (!IsPlatformSupported(platform))
            {
                var errorMessage = $"MultiPlatformDownloadService does not support {platform} platform. " +
                                   "Supported platforms: Vimeo, Dailymotion, DirectUrl";
                _logger.LogError(errorMessage);
                return DownloadResult.CreateFailure(errorMessage);
            }

            // Validate direct URL format if applicable
            if (platform == VideoPlatform.DirectUrl)
            {
                var validationError = ValidateDirectUrl(videoUrl);
                if (validationError != null)
                {
                    _logger.LogError("Direct URL validation failed for job {JobId}: {Error}", jobId, validationError);
                    return DownloadResult.CreateFailure(validationError);
                }
            }

            // Construct output path template for yt-dlp
            var outputTemplate = Path.Combine(_downloadPath, $"{jobId}.%(ext)s");

            // Build yt-dlp arguments
            var arguments = BuildYtDlpArguments(videoUrl, outputTemplate, platform);

            _logger.LogInformation(
                "Executing yt-dlp for job {JobId} with arguments: {Arguments}",
                jobId,
                arguments);

            // Execute yt-dlp process
            var processResult = await ExecuteYtDlpAsync(arguments, jobId);

            if (!processResult.Success)
            {
                _logger.LogError(
                    "yt-dlp execution failed for job {JobId}: {Error}",
                    jobId,
                    processResult.ErrorMessage);
                return DownloadResult.CreateFailure(processResult.ErrorMessage!);
            }

            // Parse JSON output from yt-dlp
            _logger.LogInformation("Parsing yt-dlp JSON output for job {JobId}", jobId);
            var metadata = ParseYtDlpOutput(processResult.Output!, jobId);

            if (metadata == null)
            {
                var errorMessage = "Failed to parse video metadata from yt-dlp output";
                _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                return DownloadResult.CreateFailure(errorMessage);
            }

            // Determine the actual downloaded file path
            var filePath = FindDownloadedFile(jobId);

            if (filePath == null || !File.Exists(filePath))
            {
                var errorMessage = "Downloaded video file not found after successful yt-dlp execution";
                _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                return DownloadResult.CreateFailure(errorMessage);
            }

            _logger.LogInformation(
                "Video download completed successfully for job {JobId}. File: {FilePath}, Size: {FileSize} MB",
                jobId,
                filePath,
                new FileInfo(filePath).Length / (1024.0 * 1024.0));

            return DownloadResult.CreateSuccess(filePath, metadata);
        }
        catch (FileNotFoundException ex)
        {
            var errorMessage = $"yt-dlp executable not found at '{_ytDlpPath}'. Please ensure yt-dlp is installed and accessible.";
            _logger.LogError(ex, "{ErrorMessage} Job {JobId}", errorMessage, jobId);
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
    /// Checks if the specified platform is supported by this service.
    /// </summary>
    /// <param name="platform">The video platform to check.</param>
    /// <returns>True if the platform is supported; otherwise, false.</returns>
    private bool IsPlatformSupported(VideoPlatform platform)
    {
        return platform is VideoPlatform.Vimeo
            or VideoPlatform.Dailymotion
            or VideoPlatform.DirectUrl;
    }

    /// <summary>
    /// Validates a direct video URL to ensure it has a supported file extension.
    /// Validates: Requirement 9.4
    /// </summary>
    /// <param name="url">The direct video URL to validate.</param>
    /// <returns>An error message if validation fails; otherwise, null.</returns>
    private string? ValidateDirectUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            var extension = Path.GetExtension(uri.AbsolutePath);

            if (string.IsNullOrEmpty(extension))
            {
                return "Direct video URL must have a file extension";
            }

            if (!SupportedExtensions.Contains(extension))
            {
                return $"Unsupported video format '{extension}'. Supported formats: {string.Join(", ", SupportedExtensions)}";
            }

            return null; // Validation passed
        }
        catch (UriFormatException)
        {
            return "Invalid URL format";
        }
    }

    /// <summary>
    /// Builds the command-line arguments for yt-dlp execution.
    /// Validates: Requirements 2.2, 2.3, 8.3
    /// </summary>
    /// <param name="videoUrl">The video URL to download.</param>
    /// <param name="outputTemplate">The output file path template.</param>
    /// <param name="platform">The video platform.</param>
    /// <returns>The formatted command-line arguments string.</returns>
    private string BuildYtDlpArguments(string videoUrl, string outputTemplate, VideoPlatform platform)
    {
        var args = new List<string>
        {
            // Select best quality format
            "-f", "best",
            
            // Output template
            "-o", $"\"{outputTemplate}\"",
            
            // Print JSON metadata to stdout
            "--print-json",
            
            // Don't print progress to stderr (cleaner output)
            "--no-progress",
            
            // Continue on download errors
            "--ignore-errors"
        };

        // Add platform-specific options
        switch (platform)
        {
            case VideoPlatform.Vimeo:
                // Vimeo-specific options (if needed in future)
                break;

            case VideoPlatform.Dailymotion:
                // Dailymotion-specific options (if needed in future)
                break;

            case VideoPlatform.DirectUrl:
                // For direct URLs, we might want to add specific headers or options
                break;
        }

        // Add the video URL (quoted for safety)
        args.Add($"\"{videoUrl}\"");

        return string.Join(" ", args);
    }

    /// <summary>
    /// Executes the yt-dlp process and captures its output.
    /// Validates: Requirements 2.2, 2.3, 2.6
    /// </summary>
    /// <param name="arguments">The command-line arguments for yt-dlp.</param>
    /// <param name="jobId">The job identifier for logging.</param>
    /// <returns>A result containing the process output or error message.</returns>
    private async Task<ProcessExecutionResult> ExecuteYtDlpAsync(string arguments, Guid jobId)
    {
        var processStartInfo = new ProcessStartInfo
        {
            FileName = _ytDlpPath,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = processStartInfo };

        try
        {
            process.Start();

            // Read output and error streams
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();

            await process.WaitForExitAsync();

            var output = await outputTask;
            var error = await errorTask;

            if (process.ExitCode == 0)
            {
                _logger.LogInformation("yt-dlp process completed successfully for job {JobId}", jobId);
                return new ProcessExecutionResult
                {
                    Success = true,
                    Output = output
                };
            }
            else
            {
                var errorMessage = ParseYtDlpError(error, process.ExitCode);
                _logger.LogError(
                    "yt-dlp process failed for job {JobId} with exit code {ExitCode}: {Error}",
                    jobId,
                    process.ExitCode,
                    errorMessage);

                return new ProcessExecutionResult
                {
                    Success = false,
                    ErrorMessage = errorMessage
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to execute yt-dlp process for job {JobId}", jobId);
            return new ProcessExecutionResult
            {
                Success = false,
                ErrorMessage = $"Failed to execute yt-dlp: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Parses yt-dlp error output to provide user-friendly error messages.
    /// Validates: Requirement 8.3
    /// </summary>
    /// <param name="errorOutput">The error output from yt-dlp.</param>
    /// <param name="exitCode">The process exit code.</param>
    /// <returns>A user-friendly error message.</returns>
    private string ParseYtDlpError(string errorOutput, int exitCode)
    {
        if (string.IsNullOrWhiteSpace(errorOutput))
        {
            return $"yt-dlp failed with exit code {exitCode}";
        }

        var lowerError = errorOutput.ToLowerInvariant();

        // Check for common error patterns
        if (lowerError.Contains("private video") || lowerError.Contains("video is private"))
        {
            return "Video is private and cannot be accessed";
        }

        if (lowerError.Contains("video unavailable") || lowerError.Contains("video not available"))
        {
            return "Video is unavailable or has been removed";
        }

        if (lowerError.Contains("unsupported url") || lowerError.Contains("no suitable extractor"))
        {
            return "Unsupported video URL or platform";
        }

        if (lowerError.Contains("http error 404"))
        {
            return "Video not found (404 error)";
        }

        if (lowerError.Contains("http error 403"))
        {
            return "Access forbidden - video may be region-restricted or require authentication";
        }

        if (lowerError.Contains("network") || lowerError.Contains("connection"))
        {
            return "Network error occurred while downloading video";
        }

        if (lowerError.Contains("format") && lowerError.Contains("not available"))
        {
            return "Requested video format is not available";
        }

        // Return the first line of error output if no specific pattern matched
        var firstLine = errorOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return firstLine ?? $"yt-dlp failed with exit code {exitCode}";
    }

    /// <summary>
    /// Parses the JSON output from yt-dlp to extract video metadata.
    /// Validates: Requirement 2.6
    /// </summary>
    /// <param name="jsonOutput">The JSON output from yt-dlp.</param>
    /// <param name="jobId">The job identifier for logging.</param>
    /// <returns>A <see cref="VideoMetadata"/> object, or null if parsing fails.</returns>
    private VideoMetadata? ParseYtDlpOutput(string jsonOutput, Guid jobId)
    {
        try
        {
            // yt-dlp outputs JSON on the last line when using --print-json
            var lines = jsonOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var jsonLine = lines.LastOrDefault(l => l.TrimStart().StartsWith("{"));

            if (string.IsNullOrWhiteSpace(jsonLine))
            {
                _logger.LogWarning("No JSON output found in yt-dlp response for job {JobId}", jobId);
                return null;
            }

            using var document = JsonDocument.Parse(jsonLine);
            var root = document.RootElement;

            // Extract metadata fields
            var title = root.TryGetProperty("title", out var titleProp)
                ? titleProp.GetString()
                : "Unknown Title";

            var duration = root.TryGetProperty("duration", out var durationProp)
                ? TimeSpan.FromSeconds(durationProp.GetDouble())
                : TimeSpan.Zero;

            var author = root.TryGetProperty("uploader", out var uploaderProp)
                ? uploaderProp.GetString()
                : root.TryGetProperty("channel", out var channelProp)
                    ? channelProp.GetString()
                    : null;

            DateTime? uploadDate = null;
            if (root.TryGetProperty("upload_date", out var uploadDateProp))
            {
                var dateString = uploadDateProp.GetString();
                if (!string.IsNullOrEmpty(dateString) && dateString.Length == 8)
                {
                    // yt-dlp returns dates in YYYYMMDD format
                    if (DateTime.TryParseExact(
                        dateString,
                        "yyyyMMdd",
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None,
                        out var parsedDate))
                    {
                        uploadDate = parsedDate;
                    }
                }
            }

            _logger.LogInformation(
                "Parsed metadata for job {JobId} - Title: {Title}, Duration: {Duration}, Author: {Author}",
                jobId,
                title,
                duration,
                author ?? "Unknown");

            return new VideoMetadata(
                title: title ?? "Unknown Title",
                duration: duration,
                author: author,
                uploadDate: uploadDate);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse JSON output from yt-dlp for job {JobId}", jobId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error parsing yt-dlp output for job {JobId}", jobId);
            return null;
        }
    }

    /// <summary>
    /// Finds the downloaded video file in the download directory.
    /// </summary>
    /// <param name="jobId">The job identifier used in the filename.</param>
    /// <returns>The full path to the downloaded file, or null if not found.</returns>
    private string? FindDownloadedFile(Guid jobId)
    {
        try
        {
            var pattern = $"{jobId}.*";
            var files = Directory.GetFiles(_downloadPath, pattern);

            if (files.Length == 0)
            {
                _logger.LogWarning("No downloaded file found for job {JobId} with pattern {Pattern}", jobId, pattern);
                return null;
            }

            if (files.Length > 1)
            {
                _logger.LogWarning(
                    "Multiple files found for job {JobId}. Using first match: {FilePath}",
                    jobId,
                    files[0]);
            }

            return files[0];
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching for downloaded file for job {JobId}", jobId);
            return null;
        }
    }

    /// <summary>
    /// Represents the result of a process execution.
    /// </summary>
    private class ProcessExecutionResult
    {
        public bool Success { get; init; }
        public string? Output { get; init; }
        public string? ErrorMessage { get; init; }
    }
}
