using Microsoft.Extensions.Logging;
using OllamaSharp;
using OllamaSharp.Models;
using VideoToPdfPipeline.Domain.Interfaces;
using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Infrastructure.Services;

/// <summary>
/// Service for structuring raw transcript text using Ollama local LLM.
/// Transforms unstructured transcription output into well-formatted, readable text.
/// Uses transcript chunking for long texts to avoid timeouts and falls back to plain formatting if Ollama is unavailable.
/// Validates: Requirements 4.1, 5.1, 8.4
/// </summary>
public class OllamaTextStructuringService : ITextStructuringService
{
    private readonly IOllamaApiClient _ollama;
    private readonly ILogger<OllamaTextStructuringService> _logger;
    private readonly string _modelName;
    private readonly TimeSpan _timeout;
    private readonly int _maxChunkCharacters;

    // Default configuration constants
    private const string DefaultModelName = "phi3"; // Lightweight, fast model
    private const int DefaultTimeoutSeconds = 900; // 15 minutes timeout for LLM processing
    private const int DefaultMaxChunkCharacters = 12000; // ~3000 tokens

    /// <summary>
    /// Initializes a new instance of the <see cref="OllamaTextStructuringService"/> class.
    /// </summary>
    /// <param name="ollama">The Ollama API client for LLM communication.</param>
    /// <param name="logger">The logger instance for logging operations.</param>
    /// <param name="modelName">The name of the Ollama model to use. Defaults to "phi3".</param>
    /// <param name="timeoutSeconds">The timeout in seconds for LLM requests. Defaults to 900 seconds.</param>
    /// <param name="maxChunkCharacters">Maximum characters per chunk for long transcripts. Defaults to 12000.</param>
    /// <exception cref="ArgumentNullException">Thrown when ollama or logger is null.</exception>
    public OllamaTextStructuringService(
        IOllamaApiClient ollama,
        ILogger<OllamaTextStructuringService> logger,
        string? modelName = null,
        int timeoutSeconds = DefaultTimeoutSeconds,
        int maxChunkCharacters = DefaultMaxChunkCharacters)
    {
        _ollama = ollama ?? throw new ArgumentNullException(nameof(ollama));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _modelName = modelName ?? DefaultModelName;
        _timeout = TimeSpan.FromSeconds(timeoutSeconds);
        _maxChunkCharacters = maxChunkCharacters > 0 ? maxChunkCharacters : DefaultMaxChunkCharacters;

        _logger.LogInformation(
            "OllamaTextStructuringService initialized with model: {ModelName}, timeout: {Timeout}s, max chunk: {MaxChunk} chars",
            _modelName,
            timeoutSeconds,
            _maxChunkCharacters);
    }

    /// <summary>
    /// Structures raw transcript text into a well-formatted document using Ollama LLM.
    /// For long transcripts, chunks them to avoid timeouts.
    /// Falls back to plain formatting if Ollama is unavailable.
    /// Validates: Requirements 4.1, 5.1, 8.4
    /// </summary>
    /// <param name="rawTranscript">The raw, unstructured transcript text.</param>
    /// <param name="metadata">The video metadata for context.</param>
    /// <returns>A <see cref="StructuringResult"/> containing the structured text or error information.</returns>
    public async Task<StructuringResult> StructureTextAsync(string rawTranscript, VideoMetadata metadata)
    {
        _logger.LogInformation(
            "Starting text structuring for video: {VideoTitle}, transcript length: {TranscriptLength} characters",
            metadata.Title,
            rawTranscript?.Length ?? 0);

        try
        {
            // Validate input (Requirement 8.4 - error handling)
            if (string.IsNullOrWhiteSpace(rawTranscript))
            {
                var errorMessage = "Raw transcript cannot be null or empty";
                _logger.LogError("{ErrorMessage}", errorMessage);
                return StructuringResult.CreateFailure(errorMessage);
            }

            if (metadata == null)
            {
                var errorMessage = "Video metadata cannot be null";
                _logger.LogError("{ErrorMessage}", errorMessage);
                return StructuringResult.CreateFailure(errorMessage);
            }

            // Check if transcript needs chunking
            if (rawTranscript.Length > _maxChunkCharacters)
            {
                _logger.LogInformation(
                    "Transcript for video {VideoTitle} exceeds max chunk size ({Length} > {MaxChunk}). Using chunking strategy.",
                    metadata.Title,
                    rawTranscript.Length,
                    _maxChunkCharacters);
                return await StructureTextWithChunkingAsync(rawTranscript, metadata);
            }

            // Process as single chunk
            return await ProcessTranscriptChunkAsync(rawTranscript, metadata, isFullTranscript: true);
        }
        catch (HttpRequestException ex)
        {
            // Ollama unavailable - fallback to plain formatting
            var errorMessage = $"Ollama service unavailable: {ex.Message}. Falling back to plain text formatting.";
            _logger.LogWarning(
                ex,
                "Ollama connection error for video: {VideoTitle}. Applying fallback plain formatting.",
                metadata.Title);
            return StructuringResult.CreateSuccess(FormatPlainText(rawTranscript));
        }
        catch (TaskCanceledException ex)
        {
            var errorMessage = $"Text structuring timed out: {ex.Message}";
            _logger.LogError(
                ex,
                "Timeout error for video: {VideoTitle}",
                metadata.Title);
            return StructuringResult.CreateFailure(errorMessage);
        }
        catch (Exception ex)
        {
            var errorMessage = $"Unexpected error during text structuring: {ex.Message}";
            _logger.LogError(
                ex,
                "Unexpected error for video: {VideoTitle}",
                metadata.Title);
            return StructuringResult.CreateFailure(errorMessage);
        }
    }

    /// <summary>
    /// Structures long transcripts by chunking them into smaller pieces.
    /// Processes each chunk and merges results.
    /// </summary>
    private async Task<StructuringResult> StructureTextWithChunkingAsync(string rawTranscript, VideoMetadata metadata)
    {
        var chunks = ChunkTranscript(rawTranscript, _maxChunkCharacters);
        _logger.LogInformation(
            "Transcript chunked into {ChunkCount} pieces for video: {VideoTitle}",
            chunks.Count,
            metadata.Title);

        var structuredChunks = new List<string>();

        for (int i = 0; i < chunks.Count; i++)
        {
            _logger.LogInformation(
                "Processing chunk {Current}/{Total} for video: {VideoTitle}",
                i + 1,
                chunks.Count,
                metadata.Title);

            var result = await ProcessTranscriptChunkAsync(
                chunks[i],
                metadata,
                isFullTranscript: false);

            if (!result.Success)
            {
                _logger.LogWarning(
                    "Chunk {Current} failed for video: {VideoTitle}. Error: {Error}",
                    i + 1,
                    metadata.Title,
                    result.ErrorMessage);
                // Continue with remaining chunks - don't fail entirely
                structuredChunks.Add(chunks[i]); // Add original if structuring fails
            }
            else
            {
                structuredChunks.Add(result.StructuredText);
            }
        }

        var mergedText = MergeChunks(structuredChunks);
        _logger.LogInformation(
            "Text structuring with chunking successful for video: {VideoTitle}, merged text length: {TextLength} characters",
            metadata.Title,
            mergedText.Length);

        return StructuringResult.CreateSuccess(mergedText);
    }

    /// <summary>
    /// Processes a single transcript chunk through the LLM.
    /// </summary>
    private async Task<StructuringResult> ProcessTranscriptChunkAsync(string chunk, VideoMetadata metadata, bool isFullTranscript)
    {
        var prompt = BuildStructuringPrompt(chunk, metadata);

        var request = new GenerateRequest
        {
            Model = _modelName,
            Prompt = prompt,
            Stream = false,
            Options = new RequestOptions
            {
                Temperature = 0.7f,
                TopP = 0.9f,
                TopK = 40
            }
        };

        _logger.LogInformation(
            "Sending structuring request to Ollama with model: {ModelName} ({FullTranscript})",
            _modelName,
            isFullTranscript ? "full" : "chunk");

        var startTime = DateTime.UtcNow;
        string? response = null;

        using (var cts = new CancellationTokenSource(_timeout))
        {
            try
            {
                var responseBuilder = new System.Text.StringBuilder();
                await foreach (var chunkResponse in _ollama.GenerateAsync(request, cts.Token))
                {
                    if (chunkResponse != null && !string.IsNullOrEmpty(chunkResponse.Response))
                    {
                        responseBuilder.Append(chunkResponse.Response);
                    }
                }
                response = responseBuilder.ToString();
            }
            catch (OperationCanceledException)
            {
                var errorMessage = $"Text structuring timed out after {_timeout.TotalSeconds} seconds";
                _logger.LogError(
                    "{ErrorMessage} for video: {VideoTitle}",
                    errorMessage,
                    metadata.Title);
                return StructuringResult.CreateFailure(errorMessage);
            }
        }

        var elapsed = DateTime.UtcNow - startTime;
        _logger.LogInformation(
            "Ollama structuring completed in {Elapsed:mm\\:ss} for video: {VideoTitle}",
            elapsed,
            metadata.Title);

        if (string.IsNullOrWhiteSpace(response))
        {
            var errorMessage = "Ollama returned an empty or null response";
            _logger.LogError(
                "{ErrorMessage} for video: {VideoTitle}",
                errorMessage,
                metadata.Title);
            return StructuringResult.CreateFailure(errorMessage);
        }

        return StructuringResult.CreateSuccess(response);
    }

    /// <summary>
    /// Splits a long transcript into overlapping chunks to avoid LLM timeouts.
    /// </summary>
    private List<string> ChunkTranscript(string transcript, int maxChars)
    {
        var chunks = new List<string>();
        if (transcript.Length <= maxChars)
        {
            chunks.Add(transcript);
            return chunks;
        }

        var overlapChars = (int)(maxChars * 0.1); // 10% overlap
        var currentPos = 0;

        while (currentPos < transcript.Length)
        {
            var endPos = Math.Min(currentPos + maxChars, transcript.Length);

            // Try to break at a sentence boundary if possible
            if (endPos < transcript.Length)
            {
                var lastPeriod = transcript.LastIndexOf('.', endPos - 1, Math.Min(100, endPos - currentPos));
                if (lastPeriod > currentPos)
                {
                    endPos = lastPeriod + 1;
                }
            }

            chunks.Add(transcript.Substring(currentPos, endPos - currentPos));
            currentPos = endPos - overlapChars;

            // Prevent infinite loops on very short maxChars
            if (currentPos <= 0 && currentPos + maxChars < transcript.Length)
            {
                currentPos = endPos;
            }
        }

        return chunks;
    }

    /// <summary>
    /// Merges structured chunks back into a single document.
    /// </summary>
    private string MergeChunks(List<string> chunks)
    {
        if (chunks.Count == 0)
            return string.Empty;

        if (chunks.Count == 1)
            return chunks[0];

        var merged = new System.Text.StringBuilder();
        foreach (var chunk in chunks)
        {
            if (merged.Length > 0 && !chunk.StartsWith("\n"))
            {
                merged.AppendLine();
            }
            merged.Append(chunk);
        }

        return merged.ToString();
    }

    /// <summary>
    /// Formats transcript as plain paragraphs (fallback when Ollama is unavailable).
    /// </summary>
    private string FormatPlainText(string rawTranscript)
    {
        // Basic formatting: split into paragraphs and clean up
        var lines = rawTranscript.Split(new[] { "\n", "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
        var paragraphs = new List<string>();
        var currentParagraph = new System.Text.StringBuilder();

        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                if (currentParagraph.Length > 0)
                {
                    paragraphs.Add(currentParagraph.ToString());
                    currentParagraph.Clear();
                }
            }
            else
            {
                if (currentParagraph.Length > 0)
                    currentParagraph.Append(" ");
                currentParagraph.Append(trimmed);
            }
        }

        if (currentParagraph.Length > 0)
            paragraphs.Add(currentParagraph.ToString());

        return string.Join("\n\n", paragraphs);
    }

    /// <summary>
    /// Builds a simplified prompt for the LLM to structure the raw transcript.
    /// </summary>
    private string BuildStructuringPrompt(string rawTranscript, VideoMetadata metadata)
    {
        _logger.LogDebug(
            "Building structuring prompt for video: {VideoTitle}",
            metadata.Title);

        var prompt = $@"Format this transcript into a readable document with sections and bullet points. Keep all content but improve readability.

Raw Transcript:
{rawTranscript}

Format the text with:
- Clear sections with ## headings
- Bullet points for key items
- Proper paragraphs
- Remove filler words (um, uh, like)

Provide ONLY the formatted document:";

        _logger.LogDebug(
            "Prompt built successfully, total length: {PromptLength} characters",
            prompt.Length);

        return prompt;
    }
}
