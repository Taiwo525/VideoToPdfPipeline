//using VideoToPdfPipeline.Domain.Enums;

//namespace VideoToPdfPipeline.Application.Interfaces;

///// <summary>
///// Service interface for validating and normalizing video URLs.
///// Validates: Requirements 1.3, 1.4, 9.1, 9.2, 9.3, 9.4
///// </summary>
//public interface IValidationService
//{
//    /// <summary>
//    /// Validates a video URL and returns the validation result.
//    /// </summary>
//    /// <param name="url">The video URL to validate.</param>
//    /// <returns>A ValidationResult containing validation status, error message, and detected platform.</returns>
//    ValidationResult ValidateUrl(string url);

//    /// <summary>
//    /// Detects the video platform from a URL.
//    /// </summary>
//    /// <param name="url">The video URL to analyze.</param>
//    /// <returns>The detected VideoPlatform.</returns>
//    VideoPlatform DetectPlatform(string url);

//    /// <summary>
//    /// Normalizes a video URL to a consistent format.
//    /// </summary>
//    /// <param name="url">The video URL to normalize.</param>
//    /// <returns>The normalized URL string.</returns>
//    string NormalizeUrl(string url);
//}

///// <summary>
///// Represents the result of a URL validation operation.
///// </summary>
//public class ValidationResult
//{
//    /// <summary>
//    /// Gets or sets a value indicating whether the URL is valid.
//    /// </summary>
//    public bool IsValid { get; set; }

//    /// <summary>
//    /// Gets or sets the error message if validation failed.
//    /// </summary>
//    public string? ErrorMessage { get; set; }

//    /// <summary>
//    /// Gets or sets the detected video platform.
//    /// </summary>
//    public VideoPlatform Platform { get; set; }
//}
