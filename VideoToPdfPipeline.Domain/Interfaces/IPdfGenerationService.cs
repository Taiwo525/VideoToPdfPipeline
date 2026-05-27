using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Domain.Interfaces;

/// <summary>
/// Service interface for generating PDF documents from structured text.
/// Validates: Requirements 5.1, 5.2, 5.3, 5.4, 5.5, 5.6, 5.7
/// </summary>
public interface IPdfGenerationService
{
    /// <summary>
    /// Generates a PDF document from structured text and video metadata.
    /// </summary>
    /// <param name="structuredText">The structured text content to include in the PDF.</param>
    /// <param name="metadata">The video metadata to include in the PDF.</param>
    /// <param name="jobId">The unique identifier for the transcription job.</param>
    /// <param name="includeTimestamps">Whether to include timestamps in the PDF.</param>
    /// <param name="segments">Optional list of transcript segments with timestamps.</param>
    /// <returns>A <see cref="PdfGenerationResult"/> containing the generation outcome.</returns>
    Task<PdfGenerationResult> GeneratePdfAsync(
        string structuredText,
        VideoMetadata metadata,
        Guid jobId,
        bool includeTimestamps,
        List<TranscriptSegment>? segments = null);
}

/// <summary>
/// Represents the result of a PDF generation operation.
/// </summary>
public sealed class PdfGenerationResult
{
    /// <summary>
    /// Gets a value indicating whether the PDF generation was successful.
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    /// Gets the file path where the generated PDF is stored.
    /// </summary>
    public string? PdfFilePath { get; init; }

    /// <summary>
    /// Gets the error message if the generation failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Gets the size of the generated PDF file in bytes.
    /// </summary>
    public long FileSizeBytes { get; init; }

    /// <summary>
    /// Creates a successful PDF generation result.
    /// </summary>
    /// <param name="pdfFilePath">The path to the generated PDF file.</param>
    /// <param name="fileSizeBytes">The size of the PDF file in bytes.</param>
    /// <returns>A successful <see cref="PdfGenerationResult"/>.</returns>
    public static PdfGenerationResult CreateSuccess(string pdfFilePath, long fileSizeBytes)
    {
        return new PdfGenerationResult
        {
            Success = true,
            PdfFilePath = pdfFilePath,
            FileSizeBytes = fileSizeBytes,
            ErrorMessage = null
        };
    }

    /// <summary>
    /// Creates a failed PDF generation result.
    /// </summary>
    /// <param name="errorMessage">The error message describing why the generation failed.</param>
    /// <returns>A failed <see cref="PdfGenerationResult"/>.</returns>
    public static PdfGenerationResult CreateFailure(string errorMessage)
    {
        return new PdfGenerationResult
        {
            Success = false,
            PdfFilePath = null,
            FileSizeBytes = 0,
            ErrorMessage = errorMessage
        };
    }
}
