using Microsoft.Extensions.Logging;
using VideoToPdfPipeline.Application.Interfaces;
using VideoToPdfPipeline.Domain.Enums;
using VideoToPdfPipeline.Domain.Interfaces;
using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Application.Jobs;

/// <summary>
/// Background job orchestrator that coordinates the entire transcription pipeline.
/// Executes all 5 stages: Download → Extract Audio → Transcribe → Structure Text → Generate PDF.
/// Validates: Requirements 2.1-2.6, 3.1-3.5, 4.1-4.7, 5.1-5.7, 7.1, 7.2, 7.5, 8.5, 10.2, 10.3
/// </summary>
public class TranscriptionPipelineJob
{
    private readonly IJobService _jobService;
    private readonly IDownloadService _downloadService;
    private readonly IAudioExtractionService _audioService;
    private readonly ITranscriptionService _transcriptionService;
    private readonly ITextStructuringService _structuringService;
    private readonly IPdfGenerationService _pdfService;
    private readonly ICleanupService _cleanupService;
    private readonly ILogger<TranscriptionPipelineJob> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TranscriptionPipelineJob"/> class.
    /// </summary>
    public TranscriptionPipelineJob(
        IJobService jobService,
        IDownloadService downloadService,
        IAudioExtractionService audioService,
        ITranscriptionService transcriptionService,
        ITextStructuringService structuringService,
        IPdfGenerationService pdfService,
        ICleanupService cleanupService,
        ILogger<TranscriptionPipelineJob> logger)
    {
        _jobService = jobService ?? throw new ArgumentNullException(nameof(jobService));
        _downloadService = downloadService ?? throw new ArgumentNullException(nameof(downloadService));
        _audioService = audioService ?? throw new ArgumentNullException(nameof(audioService));
        _transcriptionService = transcriptionService ?? throw new ArgumentNullException(nameof(transcriptionService));
        _structuringService = structuringService ?? throw new ArgumentNullException(nameof(structuringService));
        _pdfService = pdfService ?? throw new ArgumentNullException(nameof(pdfService));
        _cleanupService = cleanupService ?? throw new ArgumentNullException(nameof(cleanupService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Executes the complete transcription pipeline for a given job.
    /// This method orchestrates all 5 stages with comprehensive error handling and cleanup.
    /// Validates: Requirements 2.1-2.6, 3.1-3.5, 4.1-4.7, 5.1-5.7, 7.1, 7.2, 7.5, 8.5, 10.2, 10.3
    /// </summary>
    /// <param name="jobId">The unique identifier of the transcription job.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous pipeline execution.</returns>
    public async Task ExecutePipelineAsync(Guid jobId, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Starting transcription pipeline for job {JobId}",
            jobId);

        // Get job details
        var job = await _jobService.GetJobAsync(jobId);
        if (job == null)
        {
            _logger.LogError("Job {JobId} not found", jobId);
            return;
        }

        string? videoFilePath = job.VideoFilePath;
        string? audioFilePath = null;

        try
        {
            // ============================================================
            // STAGE 1: Download Video (if URL-based) or Skip (if file-based)
            // Validates: Requirements 2.1, 2.2, 2.3, 2.4, 2.5, 2.6
            // ============================================================
            if (!string.IsNullOrEmpty(job.VideoUrl))
            {
                _logger.LogInformation("Job {JobId}: Starting Stage 1 - Video Download", jobId);
                await _jobService.UpdateJobStatusAsync(jobId, JobStatus.Downloading, "Downloading video from YouTube");
                await _jobService.UpdateJobProgressAsync(jobId, 10);

                var downloadResult = await DownloadWithRetryAsync(job.VideoUrl, VideoPlatform.YouTube, jobId);
                
                if (!downloadResult.Success)
                {
                    _logger.LogError(
                        "Job {JobId}: Video download failed. Error: {ErrorMessage}",
                        jobId, downloadResult.ErrorMessage);
                    await _jobService.SetJobErrorAsync(jobId, downloadResult.ErrorMessage ?? "Download failed", "Download");
                    return;
                }

                videoFilePath = downloadResult.FilePath;
                _logger.LogInformation(
                    "Job {JobId}: Video downloaded successfully. File: {FilePath}, Title: {Title}",
                    jobId, videoFilePath, downloadResult.Metadata?.Title);
                await _jobService.UpdateJobProgressAsync(jobId, 20);
            }
            else
            {
                _logger.LogInformation("Job {JobId}: Skipping download - using uploaded file: {FilePath}", jobId, videoFilePath);
                await _jobService.UpdateJobProgressAsync(jobId, 20);
            }

            // ============================================================
            // STAGE 2: Extract Audio
            // Validates: Requirements 3.1, 3.2, 3.3, 3.4, 3.5
            // ============================================================
            _logger.LogInformation("Job {JobId}: Starting Stage 2 - Audio Extraction", jobId);
            await _jobService.UpdateJobStatusAsync(jobId, JobStatus.Extracting, "Extracting audio from video");
            await _jobService.UpdateJobProgressAsync(jobId, 30);

            var audioResult = await _audioService.ExtractAudioAsync(videoFilePath!, jobId);
            
            // Clean up video file immediately after audio extraction (Requirement 3.3)
            _logger.LogInformation("Job {JobId}: Cleaning up video file: {FilePath}", jobId, videoFilePath);
            await _cleanupService.DeleteFileAsync(videoFilePath);
            videoFilePath = null; // Mark as cleaned up

            if (!audioResult.Success)
            {
                _logger.LogError(
                    "Job {JobId}: Audio extraction failed. Error: {ErrorMessage}",
                    jobId, audioResult.ErrorMessage);
                await _jobService.SetJobErrorAsync(jobId, audioResult.ErrorMessage ?? "Audio extraction failed", "Audio Extraction");
                return;
            }

            audioFilePath = audioResult.AudioFilePath;
            _logger.LogInformation(
                "Job {JobId}: Audio extracted successfully. File: {FilePath}, Format: {Format}, Sample Rate: {SampleRate}Hz",
                jobId, audioFilePath, audioResult.Format, audioResult.SampleRate);
            await _jobService.UpdateJobProgressAsync(jobId, 40);

            // ============================================================
            // STAGE 3: Transcribe Audio
            // Validates: Requirements 4.1, 4.2, 4.3, 4.4, 4.5, 4.6, 4.7
            // ============================================================
            _logger.LogInformation("Job {JobId}: Starting Stage 3 - Speech Transcription", jobId);
            await _jobService.UpdateJobStatusAsync(jobId, JobStatus.Transcribing, "Transcribing speech to text");
            await _jobService.UpdateJobProgressAsync(jobId, 50);

            var transcriptionResult = await _transcriptionService.TranscribeAsync(audioFilePath, jobId, job.Options ?? new TranscriptionOptions());
            
            // Clean up audio file immediately after transcription (Requirement 4.4)
            _logger.LogInformation("Job {JobId}: Cleaning up audio file: {FilePath}", jobId, audioFilePath);
            await _cleanupService.DeleteFileAsync(audioFilePath);
            audioFilePath = null; // Mark as cleaned up

            if (!transcriptionResult.Success)
            {
                _logger.LogError(
                    "Job {JobId}: Transcription failed. Error: {ErrorMessage}",
                    jobId, transcriptionResult.ErrorMessage);
                await _jobService.SetJobErrorAsync(jobId, transcriptionResult.ErrorMessage ?? "Transcription failed", "Transcription");
                return;
            }

            _logger.LogInformation(
                "Job {JobId}: Transcription completed successfully. Detected Language: {Language}, Segments: {SegmentCount}",
                jobId, transcriptionResult.DetectedLanguage, transcriptionResult.Segments?.Count ?? 0);
            await _jobService.UpdateJobProgressAsync(jobId, 70);

            // ============================================================
            // STAGE 4: Structure Text
            // Validates: Requirements 4.1, 5.1
            // ============================================================
            _logger.LogInformation("Job {JobId}: Starting Stage 4 - Text Structuring", jobId);
            await _jobService.UpdateJobStatusAsync(jobId, JobStatus.Structuring, "Structuring transcript with LLM");
            await _jobService.UpdateJobProgressAsync(jobId, 75);

            var structuringResult = await _structuringService.StructureTextAsync(
                transcriptionResult.RawText ?? string.Empty,
                job.Metadata ?? new VideoMetadata("Unknown", TimeSpan.Zero, "Unknown", DateTime.UtcNow));

            if (!structuringResult.Success)
            {
                _logger.LogError(
                    "Job {JobId}: Text structuring failed. Error: {ErrorMessage}",
                    jobId, structuringResult.ErrorMessage);
                await _jobService.SetJobErrorAsync(jobId, structuringResult.ErrorMessage ?? "Text structuring failed", "Text Structuring");
                return;
            }

            _logger.LogInformation(
                "Job {JobId}: Text structured successfully. Length: {Length} characters",
                jobId, structuringResult.StructuredText?.Length ?? 0);
            await _jobService.UpdateJobProgressAsync(jobId, 85);

            // ============================================================
            // STAGE 5: Generate PDF
            // Validates: Requirements 5.1, 5.2, 5.3, 5.4, 5.5, 5.6, 5.7
            // ============================================================
            _logger.LogInformation("Job {JobId}: Starting Stage 5 - PDF Generation", jobId);
            await _jobService.UpdateJobStatusAsync(jobId, JobStatus.Generating, "Generating PDF document");
            await _jobService.UpdateJobProgressAsync(jobId, 90);

            var pdfResult = await _pdfService.GeneratePdfAsync(
                structuringResult.StructuredText ?? string.Empty,
                job.Metadata ?? new VideoMetadata("Unknown", TimeSpan.Zero, "Unknown", DateTime.UtcNow),
                jobId,
                job.Options?.IncludeTimestamps ?? false,
                transcriptionResult.Segments);

            if (!pdfResult.Success)
            {
                _logger.LogError(
                    "Job {JobId}: PDF generation failed. Error: {ErrorMessage}",
                    jobId, pdfResult.ErrorMessage);
                await _jobService.SetJobErrorAsync(jobId, pdfResult.ErrorMessage ?? "PDF generation failed", "PDF Generation");
                return;
            }

            _logger.LogInformation(
                "Job {JobId}: PDF generated successfully. File: {FilePath}, Size: {SizeKB} KB",
                jobId, pdfResult.PdfFilePath, pdfResult.FileSizeBytes / 1024);
            await _jobService.UpdateJobProgressAsync(jobId, 100);

            // ============================================================
            // COMPLETION
            // Validates: Requirements 5.6, 7.1
            // ============================================================
            await _jobService.UpdateJobStatusAsync(jobId, JobStatus.Completed, "Transcription completed successfully");
            
            _logger.LogInformation(
                "Job {JobId}: Pipeline completed successfully. PDF ready for download at: {PdfPath}",
                jobId, pdfResult.PdfFilePath);
        }
        catch (Exception ex)
        {
            // Comprehensive error handling for unexpected exceptions (Requirement 8.5)
            _logger.LogError(
                ex,
                "Job {JobId}: Unexpected error occurred in transcription pipeline. Stage: Unknown",
                jobId);
            
            await _jobService.SetJobErrorAsync(
                jobId,
                "An unexpected error occurred during processing. Please try again or contact support.",
                "Pipeline");
        }
        finally
        {
            // Cleanup any remaining intermediate files (Requirements 10.2, 10.3)
            try
            {
                if (!string.IsNullOrEmpty(videoFilePath))
                {
                    _logger.LogInformation("Job {JobId}: Cleaning up remaining video file in finally block", jobId);
                    await _cleanupService.DeleteFileAsync(videoFilePath);
                }

                if (!string.IsNullOrEmpty(audioFilePath))
                {
                    _logger.LogInformation("Job {JobId}: Cleaning up remaining audio file in finally block", jobId);
                    await _cleanupService.DeleteFileAsync(audioFilePath);
                }
            }
            catch (Exception cleanupEx)
            {
                // Log cleanup errors but don't fail the job
                _logger.LogWarning(
                    cleanupEx,
                    "Job {JobId}: Error during cleanup in finally block. This is non-critical.",
                    jobId);
            }
        }
    }

    /// <summary>
    /// Downloads a video with retry logic and exponential backoff.
    /// Implements retry mechanism as specified in Requirement 2.4.
    /// Validates: Requirements 2.4, 2.5
    /// </summary>
    /// <param name="videoUrl">The URL of the video to download.</param>
    /// <param name="platform">The video platform.</param>
    /// <param name="jobId">The unique identifier of the job.</param>
    /// <returns>A <see cref="DownloadResult"/> containing the download outcome.</returns>
    private async Task<DownloadResult> DownloadWithRetryAsync(
        string videoUrl,
        VideoPlatform platform,
        Guid jobId)
    {
        const int maxRetries = 3; // Requirement 2.4: retry up to three times
        int delayMs = 1000; // Start with 1 second delay

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            _logger.LogInformation(
                "Job {JobId}: Download attempt {Attempt} of {MaxRetries}",
                jobId, attempt, maxRetries);

            var result = await _downloadService.DownloadVideoAsync(videoUrl, platform, jobId);

            if (result.Success)
            {
                _logger.LogInformation(
                    "Job {JobId}: Download succeeded on attempt {Attempt}",
                    jobId, attempt);
                return result;
            }

            // If this was the last attempt, return the failure
            if (attempt >= maxRetries)
            {
                _logger.LogError(
                    "Job {JobId}: Download failed after {MaxRetries} attempts. Final error: {ErrorMessage}",
                    jobId, maxRetries, result.ErrorMessage);
                return result;
            }

            // Exponential backoff: wait before retrying (Requirement 2.4)
            _logger.LogWarning(
                "Job {JobId}: Download attempt {Attempt} failed. Error: {ErrorMessage}. Retrying in {DelayMs}ms...",
                jobId, attempt, result.ErrorMessage, delayMs);

            await Task.Delay(delayMs);
            delayMs *= 2; // Exponential backoff: 1s, 2s, 4s
        }

        // This should never be reached, but return a failure just in case
        return DownloadResult.CreateFailure("Download failed after all retry attempts");
    }
}
