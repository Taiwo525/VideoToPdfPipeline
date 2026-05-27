using System.Text.RegularExpressions;
using VideoToPdfPipeline.Domain.Interfaces;

using VideoToPdfPipeline.Domain.Enums;

namespace VideoToPdfPipeline.Application.Services;

/// <summary>
/// Service for validating and normalizing video URLs from various platforms.
/// Validates: Requirements 1.3, 1.4, 9.1, 9.2, 9.3, 9.4, 9.5
/// </summary>
public class ValidationService : IValidationService
{
    // YouTube URL patterns
    // Matches: youtube.com/watch?v=VIDEO_ID, youtu.be/VIDEO_ID, youtube.com/embed/VIDEO_ID, youtube.com/v/VIDEO_ID
    private static readonly Regex YouTubeRegex = new(
        @"^(?:https?:\/\/)?(?:www\.)?(?:youtube\.com\/(?:watch\?v=|embed\/|v\/)|youtu\.be\/)([a-zA-Z0-9_-]{11})(?:[&?].*)?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Instagram URL pattern
    // Matches: instagram.com/p/POST_ID, instagram.com/reel/REEL_ID, instagram.com/tv/VIDEO_ID
    private static readonly Regex InstagramRegex = new(
        @"^(?:https?:\/\/)?(?:www\.)?instagram\.com\/(?:p|reel|tv)\/([a-zA-Z0-9_-]+)(?:\/.*)?(?:[?&].*)?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Facebook URL pattern
    // Matches: facebook.com/watch/?v=VIDEO_ID, facebook.com/VIDEO_ID/videos/VIDEO_ID, fb.watch/VIDEO_ID
    private static readonly Regex FacebookRegex = new(
        @"^(?:https?:\/\/)?(?:www\.|m\.)?(?:facebook\.com\/(?:watch\/?\?v=|.*\/videos\/)|fb\.watch\/)([0-9]+)(?:[?&\/].*)?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Vimeo URL pattern
    // Matches: vimeo.com/VIDEO_ID, vimeo.com/channels/CHANNEL/VIDEO_ID, vimeo.com/groups/GROUP/videos/VIDEO_ID
    private static readonly Regex VimeoRegex = new(
        @"^(?:https?:\/\/)?(?:www\.)?vimeo\.com\/(?:channels\/[^\/]+\/|groups\/[^\/]+\/videos\/)?(\d+)(?:[?&].*)?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Dailymotion URL pattern
    // Matches: dailymotion.com/video/VIDEO_ID, dai.ly/VIDEO_ID
    private static readonly Regex DailymotionRegex = new(
        @"^(?:https?:\/\/)?(?:www\.)?(?:dailymotion\.com\/video\/|dai\.ly\/)([a-zA-Z0-9]+)(?:[_?&].*)?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Direct video file URL pattern
    // Matches URLs ending with supported video file extensions: .mp4, .avi, .mov, .mkv, .webm
    private static readonly Regex DirectUrlRegex = new(
        @"^(?:https?:\/\/)(?:[^\s\/]+)(?:\/[^\s]*)*\.(?:mp4|avi|mov|mkv|webm)(?:[?#].*)?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // General URL validation pattern
    private static readonly Regex UrlRegex = new(
        @"^(?:https?:\/\/)(?:[^\s\/]+)(?:\/[^\s]*)?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Validates a video URL and returns detailed validation results.
    /// Validates: Requirements 1.3, 1.4
    /// </summary>
    /// <param name="url">The video URL to validate.</param>
    /// <returns>A ValidationResult containing validation status, error message, and detected platform.</returns>
    public ValidationResult ValidateUrl(string url)
    {
        // Check for null or empty URL
        if (string.IsNullOrWhiteSpace(url))
        {
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Video URL cannot be empty or whitespace.",
                Platform = VideoPlatform.Unknown
            };
        }

        // Check URL length (max 2048 characters)
        if (url.Length > 2048)
        {
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Video URL exceeds maximum length of 2048 characters.",
                Platform = VideoPlatform.Unknown
            };
        }

        // Trim whitespace
        url = url.Trim();

        // Check if URL has a valid format
        if (!UrlRegex.IsMatch(url))
        {
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Invalid URL format. URL must start with http:// or https:// and contain a valid domain.",
                Platform = VideoPlatform.Unknown
            };
        }

        // Detect platform
        var platform = DetectPlatform(url);

        // Validate based on platform
        switch (platform)
        {
            case VideoPlatform.YouTube:
                if (!YouTubeRegex.IsMatch(url))
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Invalid YouTube URL format. Supported formats: youtube.com/watch?v=VIDEO_ID or youtu.be/VIDEO_ID",
                        Platform = VideoPlatform.YouTube
                    };
                }
                break;

            case VideoPlatform.Instagram:
                if (!InstagramRegex.IsMatch(url))
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Invalid Instagram URL format. Supported formats: instagram.com/p/POST_ID, instagram.com/reel/REEL_ID, or instagram.com/tv/VIDEO_ID",
                        Platform = VideoPlatform.Instagram
                    };
                }
                break;

            case VideoPlatform.Facebook:
                if (!FacebookRegex.IsMatch(url))
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Invalid Facebook URL format. Supported formats: facebook.com/watch/?v=VIDEO_ID or fb.watch/VIDEO_ID",
                        Platform = VideoPlatform.Facebook
                    };
                }
                break;

            case VideoPlatform.Vimeo:
                if (!VimeoRegex.IsMatch(url))
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Invalid Vimeo URL format. Supported format: vimeo.com/VIDEO_ID",
                        Platform = VideoPlatform.Vimeo
                    };
                }
                break;

            case VideoPlatform.Dailymotion:
                if (!DailymotionRegex.IsMatch(url))
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Invalid Dailymotion URL format. Supported formats: dailymotion.com/video/VIDEO_ID or dai.ly/VIDEO_ID",
                        Platform = VideoPlatform.Dailymotion
                    };
                }
                break;

            case VideoPlatform.DirectUrl:
                if (!DirectUrlRegex.IsMatch(url))
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Invalid direct video URL. Supported file extensions: .mp4, .avi, .mov, .mkv, .webm",
                        Platform = VideoPlatform.DirectUrl
                    };
                }
                break;

            case VideoPlatform.Unknown:
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Unsupported video platform. Supported platforms: YouTube (youtube.com, youtu.be), Instagram (instagram.com), Facebook (facebook.com, fb.watch), Vimeo (vimeo.com), Dailymotion (dailymotion.com, dai.ly), or direct video file URLs (.mp4, .avi, .mov, .mkv, .webm).",
                    Platform = VideoPlatform.Unknown
                };
        }

        // URL is valid
        return new ValidationResult
        {
            IsValid = true,
            ErrorMessage = null,
            Platform = platform
        };
    }

    /// <summary>
    /// Detects the video platform from a URL.
    /// Validates: Requirements 9.1, 9.2, 9.3, 9.4
    /// </summary>
    /// <param name="url">The video URL to analyze.</param>
    /// <returns>The detected VideoPlatform.</returns>
    public VideoPlatform DetectPlatform(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return VideoPlatform.Unknown;
        }

        url = url.Trim();

        // Check YouTube patterns
        if (YouTubeRegex.IsMatch(url) || 
            url.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) || 
            url.Contains("youtu.be", StringComparison.OrdinalIgnoreCase))
        {
            return VideoPlatform.YouTube;
        }

        // Check Instagram patterns
        if (InstagramRegex.IsMatch(url) || 
            url.Contains("instagram.com", StringComparison.OrdinalIgnoreCase))
        {
            return VideoPlatform.Instagram;
        }

        // Check Facebook patterns
        if (FacebookRegex.IsMatch(url) || 
            url.Contains("facebook.com", StringComparison.OrdinalIgnoreCase) || 
            url.Contains("fb.watch", StringComparison.OrdinalIgnoreCase))
        {
            return VideoPlatform.Facebook;
        }

        // Check Vimeo patterns
        if (VimeoRegex.IsMatch(url) || 
            url.Contains("vimeo.com", StringComparison.OrdinalIgnoreCase))
        {
            return VideoPlatform.Vimeo;
        }

        // Check Dailymotion patterns
        if (DailymotionRegex.IsMatch(url) || 
            url.Contains("dailymotion.com", StringComparison.OrdinalIgnoreCase) || 
            url.Contains("dai.ly", StringComparison.OrdinalIgnoreCase))
        {
            return VideoPlatform.Dailymotion;
        }

        // Check for direct video file URL
        if (DirectUrlRegex.IsMatch(url))
        {
            return VideoPlatform.DirectUrl;
        }

        return VideoPlatform.Unknown;
    }

    /// <summary>
    /// Normalizes a video URL to a consistent format.
    /// Validates: Requirements 9.5
    /// </summary>
    /// <param name="url">The video URL to normalize.</param>
    /// <returns>The normalized URL string.</returns>
    public string NormalizeUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return string.Empty;
        }

        url = url.Trim();

        var platform = DetectPlatform(url);

        switch (platform)
        {
            case VideoPlatform.YouTube:
                return NormalizeYouTubeUrl(url);

            case VideoPlatform.Instagram:
                return NormalizeInstagramUrl(url);

            case VideoPlatform.Facebook:
                return NormalizeFacebookUrl(url);

            case VideoPlatform.Vimeo:
                return NormalizeVimeoUrl(url);

            case VideoPlatform.Dailymotion:
                return NormalizeDailymotionUrl(url);

            case VideoPlatform.DirectUrl:
                return NormalizeDirectUrl(url);

            default:
                // Return original URL if platform is unknown
                return url;
        }
    }

    /// <summary>
    /// Normalizes a YouTube URL to the standard watch format.
    /// Converts youtu.be/VIDEO_ID to youtube.com/watch?v=VIDEO_ID
    /// </summary>
    private string NormalizeYouTubeUrl(string url)
    {
        var match = YouTubeRegex.Match(url);
        if (match.Success)
        {
            var videoId = match.Groups[1].Value;
            return $"https://www.youtube.com/watch?v={videoId}";
        }

        return url;
    }

    /// <summary>
    /// Normalizes an Instagram URL to the standard format.
    /// Ensures consistent https://www.instagram.com/p|reel|tv/POST_ID format
    /// </summary>
    private string NormalizeInstagramUrl(string url)
    {
        var match = InstagramRegex.Match(url);
        if (match.Success)
        {
            var postId = match.Groups[1].Value;
            // Determine the type (p, reel, or tv) from the original URL
            if (url.Contains("/reel/"))
                return $"https://www.instagram.com/reel/{postId}/";
            else if (url.Contains("/tv/"))
                return $"https://www.instagram.com/tv/{postId}/";
            else
                return $"https://www.instagram.com/p/{postId}/";
        }

        return url;
    }

    /// <summary>
    /// Normalizes a Facebook URL to the standard format.
    /// Converts fb.watch/VIDEO_ID to facebook.com/watch/?v=VIDEO_ID
    /// </summary>
    private string NormalizeFacebookUrl(string url)
    {
        var match = FacebookRegex.Match(url);
        if (match.Success)
        {
            var videoId = match.Groups[1].Value;
            return $"https://www.facebook.com/watch/?v={videoId}";
        }

        return url;
    }

    /// <summary>
    /// Normalizes a Vimeo URL to the standard format.
    /// Ensures consistent https://vimeo.com/VIDEO_ID format
    /// </summary>
    private string NormalizeVimeoUrl(string url)
    {
        var match = VimeoRegex.Match(url);
        if (match.Success)
        {
            var videoId = match.Groups[1].Value;
            return $"https://vimeo.com/{videoId}";
        }

        return url;
    }

    /// <summary>
    /// Normalizes a Dailymotion URL to the standard format.
    /// Converts dai.ly/VIDEO_ID to dailymotion.com/video/VIDEO_ID
    /// </summary>
    private string NormalizeDailymotionUrl(string url)
    {
        var match = DailymotionRegex.Match(url);
        if (match.Success)
        {
            var videoId = match.Groups[1].Value;
            return $"https://www.dailymotion.com/video/{videoId}";
        }

        return url;
    }

    /// <summary>
    /// Normalizes a direct video URL.
    /// Ensures https protocol and removes unnecessary query parameters.
    /// </summary>
    private string NormalizeDirectUrl(string url)
    {
        // Ensure https protocol
        if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            url = "https://" + url.Substring(7);
        }
        else if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            url = "https://" + url;
        }

        // Remove fragment identifiers (everything after #)
        var fragmentIndex = url.IndexOf('#');
        if (fragmentIndex >= 0)
        {
            url = url.Substring(0, fragmentIndex);
        }

        return url;
    }
}
