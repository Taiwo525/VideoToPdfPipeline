namespace VideoToPdfPipeline.Security;

/// <summary>
/// Security validator for validating URLs, file sizes, and extensions
/// </summary>
public static class SecurityValidator
{
    private static readonly string[] AllowedVideoExtensions = new[]
    {
        ".mp4", ".avi", ".mov", ".mkv", ".webm", ".flv", ".wmv", ".m4v"
    };

    private static readonly string[] AllowedSchemes = new[]
    {
        "http", "https"
    };

    private const long MaxFileSizeBytes = 5L * 1024 * 1024 * 1024; // 5 GB

    /// <summary>
    /// Validates if a video URL has a valid scheme (http/https)
    /// </summary>
    /// <param name="url">The URL to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    public static bool IsValidVideoUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        // Check if scheme is allowed
        if (!AllowedSchemes.Contains(uri.Scheme.ToLowerInvariant()))
        {
            return false;
        }

        // Check for localhost or private IP addresses (security risk)
        if (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
            uri.Host.Equals("127.0.0.1") ||
            uri.Host.StartsWith("192.168.") ||
            uri.Host.StartsWith("10.") ||
            uri.Host.StartsWith("172."))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Validates if a file size is within acceptable limits
    /// </summary>
    /// <param name="fileSizeBytes">File size in bytes</param>
    /// <returns>True if valid, false otherwise</returns>
    public static bool IsValidFileSize(long fileSizeBytes)
    {
        return fileSizeBytes > 0 && fileSizeBytes <= MaxFileSizeBytes;
    }

    /// <summary>
    /// Validates if a file extension is allowed for video files
    /// </summary>
    /// <param name="fileName">The file name or path</param>
    /// <returns>True if valid, false otherwise</returns>
    public static bool IsAllowedVideoExtension(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return AllowedVideoExtensions.Contains(extension);
    }

    /// <summary>
    /// Gets the maximum allowed file size in bytes
    /// </summary>
    public static long MaxAllowedFileSizeBytes => MaxFileSizeBytes;

    /// <summary>
    /// Gets the maximum allowed file size in a human-readable format
    /// </summary>
    public static string MaxAllowedFileSizeFormatted => "5 GB";
}
