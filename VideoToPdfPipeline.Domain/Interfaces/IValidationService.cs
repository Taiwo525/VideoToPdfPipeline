using VideoToPdfPipeline.Domain.Enums;

namespace VideoToPdfPipeline.Domain.Interfaces;

/// <summary>
/// Service interface for validating and normalizing video URLs.
/// Validates: Requirements 1.3, 1.4, 9.1, 9.2, 9.3, 9.4
/// </summary>
public interface IValidationService
{
    /// <summary>
    /// Validates a video URL and determines if it is supported.
    /// </summary>
    /// <param name="url">The video URL to validate.</param>
    /// <returns>A <see cref="ValidationResult"/> indicating whether the URL is valid.</returns>
    ValidationResult ValidateUrl(string url);

    /// <summary>
    /// Detects the video platform from a given URL.
    /// </summary>
    /// <param name="url">The video URL to analyze.</param>
    /// <returns>The detected <see cref="VideoPlatform"/>.</returns>
    VideoPlatform DetectPlatform(string url);

    /// <summary>
    /// Normalizes a video URL to a standard format.
    /// </summary>
    /// <param name="url">The video URL to normalize.</param>
    /// <returns>The normalized URL string.</returns>
    string NormalizeUrl(string url);
}

/// <summary>
/// Represents the result of a URL validation operation.
/// </summary>
public sealed class ValidationResult
{
    /// <summary>
    /// Gets a value indicating whether the URL is valid.
    /// </summary>
    public bool IsValid { get; init; }

    /// <summary>
    /// Gets the error message if validation failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Gets the detected video platform.
    /// </summary>
    public VideoPlatform Platform { get; init; }

    /// <summary>
    /// Creates a successful validation result.
    /// </summary>
    /// <param name="platform">The detected platform.</param>
    /// <returns>A successful <see cref="ValidationResult"/>.</returns>
    public static ValidationResult CreateSuccess(VideoPlatform platform)
    {
        return new ValidationResult
        {
            IsValid = true,
            Platform = platform,
            ErrorMessage = null
        };
    }

    /// <summary>
    /// Creates a failed validation result.
    /// </summary>
    /// <param name="errorMessage">The error message describing why validation failed.</param>
    /// <returns>A failed <see cref="ValidationResult"/>.</returns>
    public static ValidationResult CreateFailure(string errorMessage)
    {
        return new ValidationResult
        {
            IsValid = false,
            Platform = VideoPlatform.Unknown,
            ErrorMessage = errorMessage
        };
    }
}
