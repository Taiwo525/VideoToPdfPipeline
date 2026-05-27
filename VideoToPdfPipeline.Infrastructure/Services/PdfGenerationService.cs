using Microsoft.Extensions.Logging;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using VideoToPdfPipeline.Domain.Interfaces;
using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Infrastructure.Services;

/// <summary>
/// Service for generating PDF documents from structured text using PdfSharp.
/// Validates: Requirements 5.1, 5.2, 5.3, 5.4, 5.5, 5.6, 5.7
/// </summary>
public class PdfGenerationService : IPdfGenerationService
{
    private readonly ILogger<PdfGenerationService> _logger;
    private readonly string _pdfPath;

    // PDF formatting constants
    private const string FontFamily = "Arial";
    private const int TitleFontSize = 20;
    private const int HeadingFontSize = 16;
    private const int SubHeadingFontSize = 14;
    private const int NormalFontSize = 11;
    private const int MinimumFontSize = 11; // Requirement 5.4
    private const double PageMargin = 50;
    private const double LineHeight = 16;
    private const double BottomMargin = 50;

    /// <summary>
    /// Initializes a new instance of the <see cref="PdfGenerationService"/> class.
    /// </summary>
    /// <param name="logger">The logger instance for logging operations.</param>
    /// <param name="pdfPath">The directory path where generated PDF files will be stored. Defaults to "downloads/pdfs".</param>
    public PdfGenerationService(
        ILogger<PdfGenerationService> logger,
        string? pdfPath = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _pdfPath = pdfPath ?? Path.Combine("downloads", "pdfs");

        // Ensure PDF directory exists
        if (!Directory.Exists(_pdfPath))
        {
            Directory.CreateDirectory(_pdfPath);
            _logger.LogInformation("Created PDF directory at {PdfPath}", _pdfPath);
        }
    }

    /// <summary>
    /// Generates a PDF document from structured text and video metadata.
    /// Wraps CPU-bound operations in Task.Run to prevent thread-pool blocking.
    /// Validates: Requirements 5.1, 5.2, 5.3, 5.4, 5.5, 5.6, 5.7
    /// </summary>
    /// <param name="structuredText">The structured text content to include in the PDF.</param>
    /// <param name="metadata">The video metadata to include in the PDF.</param>
    /// <param name="jobId">The unique identifier for the transcription job.</param>
    /// <param name="includeTimestamps">Whether to include timestamps in the PDF.</param>
    /// <param name="segments">Optional list of transcript segments with timestamps.</param>
    /// <returns>A <see cref="PdfGenerationResult"/> containing the generation outcome.</returns>
    public async Task<PdfGenerationResult> GeneratePdfAsync(
        string structuredText,
        VideoMetadata metadata,
        Guid jobId,
        bool includeTimestamps,
        List<TranscriptSegment>? segments = null)
    {
        _logger.LogInformation(
            "Starting PDF generation for job {JobId}. Include timestamps: {IncludeTimestamps}",
            jobId,
            includeTimestamps);

        try
        {
            // Validate inputs
            if (string.IsNullOrWhiteSpace(structuredText))
            {
                var errorMessage = "Structured text cannot be null or empty";
                _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                return PdfGenerationResult.CreateFailure(errorMessage);
            }

            if (metadata == null)
            {
                var errorMessage = "Video metadata cannot be null";
                _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                return PdfGenerationResult.CreateFailure(errorMessage);
            }

            if (includeTimestamps && (segments == null || segments.Count == 0))
            {
                _logger.LogWarning(
                    "Timestamps requested but no segments provided for job {JobId}. Falling back to structured text only.",
                    jobId);
                includeTimestamps = false;
            }

            // Run CPU-bound PDF generation on thread pool to avoid blocking
            var result = await Task.Run(() =>
            {
                // Create PDF document (Requirement 5.1)
                var document = new PdfDocument();

                try
                {
                    // Configure PDF document properties (Requirement 5.2, 5.3)
                    ConfigureDocumentProperties(document, metadata);

                    _logger.LogInformation(
                        "Configured PDF document properties for job {JobId}. Title: {Title}",
                        jobId,
                        metadata.Title);

                    // Add metadata page with video information (Requirement 5.2, 5.3)
                    AddMetadataPage(document, metadata);

                    _logger.LogInformation("Added metadata page for job {JobId}", jobId);

                    // Add content pages (Requirement 5.1, 5.4, 5.5)
                    if (includeTimestamps && segments != null)
                    {
                        AddTimestampedContent(document, segments);
                        _logger.LogInformation(
                            "Added timestamped content with {SegmentCount} segments for job {JobId}",
                            segments.Count,
                            jobId);
                    }
                    else
                    {
                        AddStructuredContent(document, structuredText);
                        _logger.LogInformation("Added structured content for job {JobId}", jobId);
                    }

                    // Save PDF to file (Requirement 5.6)
                    var outputPath = Path.Combine(_pdfPath, $"{jobId}.pdf");

                    try
                    {
                        document.Save(outputPath);
                        _logger.LogInformation(
                            "PDF document saved successfully to {OutputPath} for job {JobId}",
                            outputPath,
                            jobId);
                    }
                    catch (Exception ex)
                    {
                        var errorMessage = $"Failed to save PDF document: {ex.Message}";
                        _logger.LogError(ex, "Failed to save PDF for job {JobId}", jobId);
                        return (success: false, outputPath: "", error: errorMessage);
                    }

                    // Validate output file was created
                    if (!File.Exists(outputPath))
                    {
                        var errorMessage = "PDF generation completed but output file was not created";
                        _logger.LogError("{ErrorMessage} for job {JobId}", errorMessage, jobId);
                        return (success: false, outputPath: "", error: errorMessage);
                    }

                    return (success: true, outputPath: outputPath, error: "");
                }
                finally
                {
                    // Properly dispose the PdfDocument to release GDI handles on Windows
                    document?.Dispose();
                }
            });

            if (result.success)
            {
                var info = new FileInfo(result.outputPath);
                _logger.LogInformation(
                    "PDF generation successful for job {JobId}. File size: {FileSize} KB",
                    jobId,
                    info.Length / 1024);
                return PdfGenerationResult.CreateSuccess(result.outputPath, info.Length);
            }
            else
            {
                return PdfGenerationResult.CreateFailure(result.error);
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            var errorMessage = $"Access denied to file system: {ex.Message}";
            _logger.LogError(ex, "Access denied error for job {JobId}", jobId);
            return PdfGenerationResult.CreateFailure(errorMessage);
        }
        catch (IOException ex)
        {
            var errorMessage = $"File system error occurred: {ex.Message}";
            _logger.LogError(ex, "File system error for job {JobId}", jobId);
            return PdfGenerationResult.CreateFailure(errorMessage);
        }
        catch (Exception ex)
        {
            // Catch-all for unexpected errors (Requirement 5.7)
            var errorMessage = $"Unexpected error during PDF generation: {ex.Message}";
            _logger.LogError(ex, "Unexpected error for job {JobId}", jobId);
            return PdfGenerationResult.CreateFailure(errorMessage);
        }
    }

    /// <summary>
    /// Configures PDF document properties including title, author, and creation date.
    /// Validates: Requirements 5.2, 5.3
    /// </summary>
    /// <param name="document">The PDF document to configure.</param>
    /// <param name="metadata">The video metadata containing document information.</param>
    private void ConfigureDocumentProperties(PdfDocument document, VideoMetadata metadata)
    {
        try
        {
            // Set document title (Requirement 5.2)
            document.Info.Title = $"Transcript: {metadata.Title}";

            // Set document author (Requirement 5.2)
            if (!string.IsNullOrWhiteSpace(metadata.Author))
            {
                document.Info.Author = metadata.Author;
            }

            // Set creation date (Requirement 5.3)
            document.Info.CreationDate = DateTime.Now;

            // Set subject with upload date if available (Requirement 5.3)
            if (metadata.UploadDate.HasValue)
            {
                document.Info.Subject = $"Video transcript from {metadata.UploadDate.Value:yyyy-MM-dd}";
            }
            else
            {
                document.Info.Subject = "Video transcript";
            }

            // Set additional metadata
            document.Info.Creator = "Video Transcription Application";

            _logger.LogDebug(
                "Document properties configured: Title={Title}, Author={Author}, CreationDate={CreationDate}",
                document.Info.Title,
                document.Info.Author,
                document.Info.CreationDate);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to set some document properties, continuing with defaults");
        }
    }

    /// <summary>
    /// Adds a metadata page with video information to the PDF document.
    /// Validates: Requirements 5.2, 5.3
    /// </summary>
    /// <param name="document">The PDF document to add the page to.</param>
    /// <param name="metadata">The video metadata to display.</param>
    private void AddMetadataPage(PdfDocument document, VideoMetadata metadata)
    {
        try
        {
            var page = document.AddPage();
            var gfx = XGraphics.FromPdfPage(page);

            var titleFont = new XFont(FontFamily, TitleFontSize, XFontStyleEx.Bold);
            var normalFont = new XFont(FontFamily, NormalFontSize, XFontStyleEx.Regular);

            double yPos = 100;

            // Draw main title
            gfx.DrawString(
                "Video Transcript",
                titleFont,
                XBrushes.Black,
                new XRect(0, yPos, page.Width, 30),
                XStringFormats.TopCenter);

            yPos += 60;

            // Draw video title (Requirement 5.2)
            DrawMetadataField(gfx, normalFont, ref yPos, page.Width, "Title:", metadata.Title);

            // Draw author if available (Requirement 5.2)
            if (!string.IsNullOrWhiteSpace(metadata.Author))
            {
                DrawMetadataField(gfx, normalFont, ref yPos, page.Width, "Author:", metadata.Author);
            }

            // Draw duration (Requirement 5.2)
            DrawMetadataField(
                gfx,
                normalFont,
                ref yPos,
                page.Width,
                "Duration:",
                FormatDuration(metadata.Duration));

            // Draw upload date if available (Requirement 5.2)
            if (metadata.UploadDate.HasValue)
            {
                DrawMetadataField(
                    gfx,
                    normalFont,
                    ref yPos,
                    page.Width,
                    "Upload Date:",
                    metadata.UploadDate.Value.ToString("yyyy-MM-dd"));
            }

            // Draw transcription date (Requirement 5.3)
            DrawMetadataField(
                gfx,
                normalFont,
                ref yPos,
                page.Width,
                "Transcribed:",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            _logger.LogDebug("Metadata page added successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding metadata page");
            throw;
        }
    }

    /// <summary>
    /// Draws a metadata field (label and value) on the PDF page.
    /// </summary>
    /// <param name="gfx">The graphics context.</param>
    /// <param name="font">The font to use.</param>
    /// <param name="yPos">The current Y position (will be updated).</param>
    /// <param name="pageWidth">The width of the page.</param>
    /// <param name="label">The field label.</param>
    /// <param name="value">The field value.</param>
    private void DrawMetadataField(
        XGraphics gfx,
        XFont font,
        ref double yPos,
        double pageWidth,
        string label,
        string value)
    {
        var text = $"{label} {value}";
        gfx.DrawString(
            text,
            font,
            XBrushes.Black,
            new XRect(PageMargin, yPos, pageWidth - (2 * PageMargin), 20),
            XStringFormats.TopLeft);

        yPos += 30;
    }

    /// <summary>
    /// Adds structured content with markdown parsing to the PDF document.
    /// Validates: Requirements 5.1, 5.4
    /// </summary>
    /// <param name="document">The PDF document to add content to.</param>
    /// <param name="structuredText">The structured text content to add.</param>
    private void AddStructuredContent(PdfDocument document, string structuredText)
    {
        try
        {
            var page = document.AddPage();
            var gfx = XGraphics.FromPdfPage(page);

            double yPos = PageMargin;
            double maxWidth = page.Width - (2 * PageMargin);

            var lines = structuredText.Split('\n');

            _logger.LogDebug("Processing {LineCount} lines of structured content", lines.Length);

            foreach (var line in lines)
            {
                // Check if we need a new page
                if (yPos > page.Height - BottomMargin)
                {
                    page = document.AddPage();
                    gfx = XGraphics.FromPdfPage(page);
                    yPos = PageMargin;

                    _logger.LogDebug("Added new page for long content");
                }

                // Parse markdown-style formatting
                var (displayText, fontStyle) = ParseMarkdown(line);
                var currentFont = new XFont(FontFamily, fontStyle.Size, fontStyle.Style);

                // Handle word wrapping for long lines
                var wrappedLines = WrapText(gfx, displayText, currentFont, maxWidth);

                foreach (var wrappedLine in wrappedLines)
                {
                    // Check again after wrapping
                    if (yPos > page.Height - BottomMargin)
                    {
                        page = document.AddPage();
                        gfx = XGraphics.FromPdfPage(page);
                        yPos = PageMargin;
                    }

                    gfx.DrawString(
                        wrappedLine,
                        currentFont,
                        XBrushes.Black,
                        new XRect(PageMargin, yPos, maxWidth, LineHeight),
                        XStringFormats.TopLeft);

                    yPos += LineHeight;
                }

                // Add extra spacing for headings
                yPos += (fontStyle.LineMultiplier - 1.0) * LineHeight;
            }

            _logger.LogDebug("Structured content added successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding structured content");
            throw;
        }
    }

    /// <summary>
    /// Adds timestamped content for segment-based PDFs.
    /// Validates: Requirements 5.1, 5.4, 5.5
    /// </summary>
    /// <param name="document">The PDF document to add content to.</param>
    /// <param name="segments">The transcript segments with timestamps.</param>
    private void AddTimestampedContent(PdfDocument document, List<TranscriptSegment> segments)
    {
        try
        {
            var page = document.AddPage();
            var gfx = XGraphics.FromPdfPage(page);

            var normalFont = new XFont(FontFamily, NormalFontSize, XFontStyleEx.Regular);
            var timestampFont = new XFont(FontFamily, NormalFontSize, XFontStyleEx.Bold);

            double yPos = PageMargin;
            double maxWidth = page.Width - (2 * PageMargin);
            double timestampWidth = 100; // Width reserved for timestamp
            double textWidth = maxWidth - timestampWidth - 10; // 10px gap

            _logger.LogDebug("Processing {SegmentCount} timestamped segments", segments.Count);

            foreach (var segment in segments)
            {
                // Check if we need a new page
                if (yPos > page.Height - BottomMargin)
                {
                    page = document.AddPage();
                    gfx = XGraphics.FromPdfPage(page);
                    yPos = PageMargin;

                    _logger.LogDebug("Added new page for timestamped content");
                }

                // Draw timestamp (Requirement 5.5)
                var timestamp = FormatTimestamp(segment.StartTime);
                gfx.DrawString(
                    timestamp,
                    timestampFont,
                    XBrushes.DarkBlue,
                    new XRect(PageMargin, yPos, timestampWidth, LineHeight),
                    XStringFormats.TopLeft);

                // Draw segment text with word wrapping
                var wrappedLines = WrapText(gfx, segment.Text, normalFont, textWidth);

                foreach (var wrappedLine in wrappedLines)
                {
                    // Check again after wrapping
                    if (yPos > page.Height - BottomMargin)
                    {
                        page = document.AddPage();
                        gfx = XGraphics.FromPdfPage(page);
                        yPos = PageMargin;
                    }

                    gfx.DrawString(
                        wrappedLine,
                        normalFont,
                        XBrushes.Black,
                        new XRect(PageMargin + timestampWidth + 10, yPos, textWidth, LineHeight),
                        XStringFormats.TopLeft);

                    yPos += LineHeight;
                }

                // Add small gap between segments
                yPos += 5;
            }

            _logger.LogDebug("Timestamped content added successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding timestamped content");
            throw;
        }
    }

    /// <summary>
    /// Parses markdown-style formatting from a line of text.
    /// Helper for formatting structured content.
    /// </summary>
    /// <param name="line">The line of text to parse.</param>
    /// <returns>A tuple containing the display text and font style.</returns>
    private (string text, FontStyle style) ParseMarkdown(string line)
    {
        // Handle empty lines
        if (string.IsNullOrWhiteSpace(line))
        {
            return (string.Empty, new FontStyle
            {
                Size = NormalFontSize,
                Style = XFontStyleEx.Regular,
                LineMultiplier = 0.5
            });
        }

        // Heading level 1: # Text
        if (line.StartsWith("# "))
        {
            return (line.Substring(2), new FontStyle
            {
                Size = HeadingFontSize,
                Style = XFontStyleEx.Bold,
                LineMultiplier = 1.5
            });
        }

        // Heading level 2: ## Text
        if (line.StartsWith("## "))
        {
            return (line.Substring(3), new FontStyle
            {
                Size = SubHeadingFontSize,
                Style = XFontStyleEx.Bold,
                LineMultiplier = 1.3
            });
        }

        // Heading level 3: ### Text
        if (line.StartsWith("### "))
        {
            return (line.Substring(4), new FontStyle
            {
                Size = NormalFontSize + 1,
                Style = XFontStyleEx.Bold,
                LineMultiplier = 1.2
            });
        }

        // Bullet point: - Text
        if (line.StartsWith("- "))
        {
            return ("  • " + line.Substring(2), new FontStyle
            {
                Size = NormalFontSize,
                Style = XFontStyleEx.Regular,
                LineMultiplier = 1.0
            });
        }

        // Numbered list: 1. Text (simple detection)
        if (line.Length > 2 && char.IsDigit(line[0]) && line[1] == '.')
        {
            return (line, new FontStyle
            {
                Size = NormalFontSize,
                Style = XFontStyleEx.Regular,
                LineMultiplier = 1.0
            });
        }

        // Default: normal text
        return (line, new FontStyle
        {
            Size = NormalFontSize,
            Style = XFontStyleEx.Regular,
            LineMultiplier = 1.0
        });
    }

    /// <summary>
    /// Wraps text to fit within a specified width.
    /// </summary>
    /// <param name="gfx">The graphics context.</param>
    /// <param name="text">The text to wrap.</param>
    /// <param name="font">The font being used.</param>
    /// <param name="maxWidth">The maximum width in points.</param>
    /// <returns>A list of wrapped text lines.</returns>
    private List<string> WrapText(XGraphics gfx, string text, XFont font, double maxWidth)
    {
        var lines = new List<string>();

        if (string.IsNullOrWhiteSpace(text))
        {
            lines.Add(string.Empty);
            return lines;
        }

        var words = text.Split(' ');
        var currentLine = string.Empty;

        foreach (var word in words)
        {
            var testLine = string.IsNullOrEmpty(currentLine) ? word : currentLine + " " + word;
            var size = gfx.MeasureString(testLine, font);

            if (size.Width > maxWidth && !string.IsNullOrEmpty(currentLine))
            {
                // Current line is full, add it and start a new line
                lines.Add(currentLine);
                currentLine = word;
            }
            else
            {
                currentLine = testLine;
            }
        }

        // Add the last line
        if (!string.IsNullOrEmpty(currentLine))
        {
            lines.Add(currentLine);
        }

        return lines;
    }

    /// <summary>
    /// Formats a TimeSpan as a timestamp string (HH:MM:SS).
    /// </summary>
    /// <param name="time">The time to format.</param>
    /// <returns>A formatted timestamp string.</returns>
    private string FormatTimestamp(TimeSpan time)
    {
        return $"[{time:hh\\:mm\\:ss}]";
    }

    /// <summary>
    /// Formats a TimeSpan as a duration string (HH:MM:SS).
    /// </summary>
    /// <param name="duration">The duration to format.</param>
    /// <returns>A formatted duration string.</returns>
    private string FormatDuration(TimeSpan duration)
    {
        if (duration.TotalHours >= 1)
        {
            return $"{(int)duration.TotalHours}h {duration.Minutes}m {duration.Seconds}s";
        }
        else if (duration.TotalMinutes >= 1)
        {
            return $"{duration.Minutes}m {duration.Seconds}s";
        }
        else
        {
            return $"{duration.Seconds}s";
        }
    }

    /// <summary>
    /// Internal class to represent font styling information.
    /// </summary>
    private class FontStyle
    {
        public int Size { get; set; }
        public XFontStyleEx Style { get; set; }
        public double LineMultiplier { get; set; }
    }
}
