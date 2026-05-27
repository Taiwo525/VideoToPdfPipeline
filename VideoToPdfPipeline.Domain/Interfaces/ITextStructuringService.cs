using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Domain.Interfaces;

/// <summary>
/// Service interface for structuring raw transcript text using local LLM.
/// This service transforms unstructured transcription output into well-formatted,
/// readable text with proper sections, headings, and formatting.
/// </summary>
public interface ITextStructuringService
{
    /// <summary>
    /// Structures raw transcript text into a well-formatted document.
    /// </summary>
    /// <param name="rawTranscript">The raw, unstructured transcript text.</param>
    /// <param name="metadata">The video metadata for context.</param>
    /// <returns>A <see cref="StructuringResult"/> containing the structured text.</returns>
    Task<StructuringResult> StructureTextAsync(string rawTranscript, VideoMetadata metadata);
}

/// <summary>
/// Represents the result of a text structuring operation.
/// </summary>
public sealed class StructuringResult
{
    /// <summary>
    /// Gets a value indicating whether the text structuring was successful.
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    /// Gets the structured, formatted text.
    /// </summary>
    public string? StructuredText { get; init; }

    /// <summary>
    /// Gets the error message if the structuring failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Creates a successful text structuring result.
    /// </summary>
    /// <param name="structuredText">The structured and formatted text.</param>
    /// <returns>A successful <see cref="StructuringResult"/>.</returns>
    public static StructuringResult CreateSuccess(string structuredText)
    {
        return new StructuringResult
        {
            Success = true,
            StructuredText = structuredText,
            ErrorMessage = null
        };
    }

    /// <summary>
    /// Creates a failed text structuring result.
    /// </summary>
    /// <param name="errorMessage">The error message describing why the structuring failed.</param>
    /// <returns>A failed <see cref="StructuringResult"/>.</returns>
    public static StructuringResult CreateFailure(string errorMessage)
    {
        return new StructuringResult
        {
            Success = false,
            StructuredText = null,
            ErrorMessage = errorMessage
        };
    }
}
