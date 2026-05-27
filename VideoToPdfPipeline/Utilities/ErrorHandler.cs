namespace VideoToPdfPipeline.Utilities;

/// <summary>
/// Error category enumeration for classifying errors
/// </summary>
public enum ErrorCategory
{
    Validation,
    Download,
    AudioExtraction,
    Transcription,
    TextStructuring,
    PdfGeneration,
    Storage,
    Network,
    Configuration,
    Unknown
}

/// <summary>
/// Utility class for handling and mapping errors to user-friendly messages
/// </summary>
public static class ErrorHandler
{
    /// <summary>
    /// Gets a user-friendly error message based on the exception and category
    /// </summary>
    /// <param name="exception">The exception that occurred</param>
    /// <param name="category">The error category</param>
    /// <returns>User-friendly error message</returns>
    public static string GetUserFriendlyMessage(Exception exception, ErrorCategory category)
    {
        return category switch
        {
            ErrorCategory.Validation => GetValidationMessage(exception),
            ErrorCategory.Download => GetDownloadMessage(exception),
            ErrorCategory.AudioExtraction => GetAudioExtractionMessage(exception),
            ErrorCategory.Transcription => GetTranscriptionMessage(exception),
            ErrorCategory.TextStructuring => GetTextStructuringMessage(exception),
            ErrorCategory.PdfGeneration => GetPdfGenerationMessage(exception),
            ErrorCategory.Storage => GetStorageMessage(exception),
            ErrorCategory.Network => GetNetworkMessage(exception),
            ErrorCategory.Configuration => GetConfigurationMessage(exception),
            _ => "An unexpected error occurred. Please try again later."
        };
    }

    private static string GetValidationMessage(Exception exception)
    {
        if (exception.Message.Contains("URL", StringComparison.OrdinalIgnoreCase))
        {
            return "The provided video URL is invalid or not supported. Please check the URL and try again.";
        }

        if (exception.Message.Contains("platform", StringComparison.OrdinalIgnoreCase))
        {
            return "The video platform is not supported. Supported platforms: YouTube, Vimeo, Dailymotion, and direct video URLs.";
        }

        return "The request contains invalid data. Please check your input and try again.";
    }

    private static string GetDownloadMessage(Exception exception)
    {
        if (exception.Message.Contains("not found", StringComparison.OrdinalIgnoreCase) ||
            exception.Message.Contains("404", StringComparison.OrdinalIgnoreCase))
        {
            return "The video could not be found. It may have been removed or the URL is incorrect.";
        }

        if (exception.Message.Contains("private", StringComparison.OrdinalIgnoreCase) ||
            exception.Message.Contains("restricted", StringComparison.OrdinalIgnoreCase))
        {
            return "The video is private or restricted and cannot be accessed.";
        }

        if (exception.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase))
        {
            return "The video download timed out. The video may be too large or the connection is slow.";
        }

        return "Failed to download the video. Please check the URL and try again.";
    }

    private static string GetAudioExtractionMessage(Exception exception)
    {
        if (exception.Message.Contains("FFmpeg", StringComparison.OrdinalIgnoreCase))
        {
            return "Audio extraction failed. FFmpeg may not be installed or configured correctly.";
        }

        if (exception.Message.Contains("format", StringComparison.OrdinalIgnoreCase))
        {
            return "The video format is not supported for audio extraction.";
        }

        return "Failed to extract audio from the video. Please try again.";
    }

    private static string GetTranscriptionMessage(Exception exception)
    {
        if (exception.Message.Contains("model", StringComparison.OrdinalIgnoreCase))
        {
            return "The transcription model could not be loaded. Please ensure Whisper models are properly installed.";
        }

        if (exception.Message.Contains("language", StringComparison.OrdinalIgnoreCase))
        {
            return "The audio language could not be detected or is not supported.";
        }

        if (exception.Message.Contains("no speech", StringComparison.OrdinalIgnoreCase))
        {
            return "No speech was detected in the audio. The video may not contain spoken content.";
        }

        return "Failed to transcribe the audio. Please try again.";
    }

    private static string GetTextStructuringMessage(Exception exception)
    {
        if (exception.Message.Contains("Ollama", StringComparison.OrdinalIgnoreCase))
        {
            return "The text structuring service (Ollama) is not available. Please ensure Ollama is running.";
        }

        if (exception.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase))
        {
            return "Text structuring timed out. The transcript may be too long.";
        }

        return "Failed to structure the transcript text. Please try again.";
    }

    private static string GetPdfGenerationMessage(Exception exception)
    {
        if (exception.Message.Contains("font", StringComparison.OrdinalIgnoreCase))
        {
            return "PDF generation failed due to font issues. Please check system fonts.";
        }

        if (exception.Message.Contains("memory", StringComparison.OrdinalIgnoreCase))
        {
            return "PDF generation failed due to insufficient memory. The transcript may be too large.";
        }

        return "Failed to generate the PDF document. Please try again.";
    }

    private static string GetStorageMessage(Exception exception)
    {
        if (exception.Message.Contains("disk", StringComparison.OrdinalIgnoreCase) ||
            exception.Message.Contains("space", StringComparison.OrdinalIgnoreCase))
        {
            return "Insufficient disk space. Please free up some space and try again.";
        }

        if (exception.Message.Contains("permission", StringComparison.OrdinalIgnoreCase) ||
            exception.Message.Contains("access denied", StringComparison.OrdinalIgnoreCase))
        {
            return "Storage access denied. Please check file permissions.";
        }

        return "A storage error occurred. Please try again.";
    }

    private static string GetNetworkMessage(Exception exception)
    {
        if (exception.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase))
        {
            return "Network request timed out. Please check your internet connection and try again.";
        }

        if (exception.Message.Contains("connection", StringComparison.OrdinalIgnoreCase))
        {
            return "Network connection failed. Please check your internet connection.";
        }

        return "A network error occurred. Please try again.";
    }

    private static string GetConfigurationMessage(Exception exception)
    {
        return "A configuration error occurred. Please check the application settings.";
    }

    /// <summary>
    /// Determines the error category from an exception
    /// </summary>
    /// <param name="exception">The exception to categorize</param>
    /// <returns>The error category</returns>
    public static ErrorCategory DetermineCategory(Exception exception)
    {
        var message = exception.Message.ToLowerInvariant();

        if (message.Contains("url") || message.Contains("validation") || message.Contains("invalid"))
            return ErrorCategory.Validation;

        if (message.Contains("download") || message.Contains("video"))
            return ErrorCategory.Download;

        if (message.Contains("audio") || message.Contains("ffmpeg"))
            return ErrorCategory.AudioExtraction;

        if (message.Contains("transcri") || message.Contains("whisper"))
            return ErrorCategory.Transcription;

        if (message.Contains("ollama") || message.Contains("structur"))
            return ErrorCategory.TextStructuring;

        if (message.Contains("pdf") || message.Contains("document"))
            return ErrorCategory.PdfGeneration;

        if (message.Contains("storage") || message.Contains("disk") || message.Contains("file"))
            return ErrorCategory.Storage;

        if (message.Contains("network") || message.Contains("connection") || message.Contains("timeout"))
            return ErrorCategory.Network;

        if (message.Contains("config") || message.Contains("setting"))
            return ErrorCategory.Configuration;

        return ErrorCategory.Unknown;
    }
}
