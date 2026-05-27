using Hangfire;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VideoToPdfPipeline.Application.DTOs;
using VideoToPdfPipeline.Application.Interfaces;
using VideoToPdfPipeline.Application.Jobs;
using VideoToPdfPipeline.Configuration;
using VideoToPdfPipeline.Domain.Enums;
using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Controllers;

/// <summary>
/// API controller for video transcription operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class TranscriptionController : ControllerBase
{
    private readonly IJobService _jobService;
    private readonly ILogger<TranscriptionController> _logger;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly StorageSettings _storageSettings;

    public TranscriptionController(
        IJobService jobService,
        ILogger<TranscriptionController> logger,
        IBackgroundJobClient backgroundJobClient,
        IOptions<StorageSettings> storageSettings)
    {
        _jobService = jobService;
        _logger = logger;
        _backgroundJobClient = backgroundJobClient;
        _storageSettings = storageSettings.Value;
    }

    /// <summary>
    /// Create a new transcription job from YouTube URL
    /// </summary>
    /// <param name="request">Transcription request containing video URL and options</param>
    /// <returns>Created job details</returns>
    [HttpPost("youtube")]
    [ProducesResponseType(typeof(TranscriptionJobResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TranscriptionJobResponse>> CreateYoutubeTranscription(
        [FromBody] CreateTranscriptionRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid transcription request: {Errors}", 
                    string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
                return BadRequest(ModelState);
            }

            _logger.LogInformation("Creating transcription job for YouTube URL: {VideoUrl}", request.VideoUrl);

            // Create the job
            var jobId = await _jobService.CreateJobAsync(request.VideoUrl, request.Options);

            // Enqueue the background job
            var hangfireJobId = _backgroundJobClient.Enqueue<TranscriptionPipelineJob>(
                pipeline => pipeline.ExecutePipelineAsync(jobId, CancellationToken.None));

            _logger.LogInformation("Transcription job created with ID: {JobId}, Hangfire Job ID: {HangfireJobId}", 
                jobId, hangfireJobId);

            // Get the job details to return
            var jobStatus = await _jobService.GetJobStatusAsync(jobId);

            return CreatedAtAction(
                nameof(GetTranscription),
                new { jobId = jobId },
                jobStatus);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid video URL: {VideoUrl}", request.VideoUrl);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create transcription job for URL: {VideoUrl}", request.VideoUrl);
            return StatusCode(500, new { error = "An error occurred while creating the transcription job" });
        }
    }

    /// <summary>
    /// Create a new transcription job from uploaded video file
    /// </summary>
    /// <param name="file">Video file to transcribe</param>
    /// <param name="preferredLanguage">Preferred language for transcription (optional)</param>
    /// <param name="includeTimestamps">Include timestamps in PDF (optional)</param>
    /// <param name="modelSize">Whisper model size (optional)</param>
    /// <returns>Created job details</returns>
    [HttpPost("upload/video")]
    [ProducesResponseType(typeof(TranscriptionJobResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    [RequestSizeLimit(5L * 1024 * 1024 * 1024)] // 5 GB limit
    public async Task<ActionResult<TranscriptionJobResponse>> UploadVideo(
        IFormFile file,
        [FromForm] string? preferredLanguage = null,
        [FromForm] bool includeTimestamps = true,
        [FromForm] string? modelSize = "Base")
    {
        try
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { error = "No file uploaded" });
            }

            // Validate file extension
            var allowedExtensions = new[] { ".mp4", ".avi", ".mov", ".mkv", ".webm", ".flv", ".wmv", ".m4v" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                return BadRequest(new { error = $"Unsupported file type. Allowed: {string.Join(", ", allowedExtensions)}" });
            }

            // Validate file size
            if (file.Length > 5L * 1024 * 1024 * 1024) // 5 GB
            {
                return BadRequest(new { error = "File size exceeds 5 GB limit" });
            }

            _logger.LogInformation("Uploading video file: {FileName}, Size: {Size} MB", 
                file.FileName, file.Length / (1024.0 * 1024.0));

            // Generate job ID
            var jobId = Guid.NewGuid();

            // Save uploaded file
            var videoPath = Path.Combine(_storageSettings.VideoPath, $"{jobId}{extension}");
            using (var stream = new FileStream(videoPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            _logger.LogInformation("Video file saved to: {VideoPath}", videoPath);

            // Parse model size
            var parsedModelSize = Enum.TryParse<WhisperModelSize>(modelSize ?? "Base", ignoreCase: true, out var size)
                ? size
                : WhisperModelSize.Base;

            // Create transcription options using the constructor
            var options = new TranscriptionOptions(
                preferredLanguage: preferredLanguage,
                includeTimestamps: includeTimestamps,
                modelSize: parsedModelSize);

            // Create metadata
            var metadata = new VideoMetadata(
                title: Path.GetFileNameWithoutExtension(file.FileName),
                duration: TimeSpan.Zero, // Will be determined during processing
                author: "Uploaded",
                uploadDate: DateTime.UtcNow);

            // Note: File-based transcription not yet fully implemented via IJobService
            _logger.LogWarning("File-based transcription not yet fully implemented. Job {JobId} created but may need additional setup.", jobId);

            // Enqueue the background job
            var hangfireJobId = _backgroundJobClient.Enqueue<TranscriptionPipelineJob>(
                pipeline => pipeline.ExecutePipelineAsync(jobId, CancellationToken.None));

            _logger.LogInformation("Transcription job created with ID: {JobId}, Hangfire Job ID: {HangfireJobId}", 
                jobId, hangfireJobId);

            // Get the job details to return
            var jobStatus = await _jobService.GetJobStatusAsync(jobId);

            return CreatedAtAction(
                nameof(GetTranscription),
                new { jobId = jobId },
                jobStatus);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create transcription job from uploaded video");
            return StatusCode(500, new { error = "An error occurred while processing the uploaded video" });
        }
    }

    /// <summary>
    /// Create a new transcription job from uploaded audio file
    /// </summary>
    /// <param name="file">Audio file to transcribe</param>
    /// <param name="preferredLanguage">Preferred language for transcription (optional)</param>
    /// <param name="includeTimestamps">Include timestamps in PDF (optional)</param>
    /// <param name="modelSize">Whisper model size (optional)</param>
    /// <returns>Created job details</returns>
    [HttpPost("upload/audio")]
    [ProducesResponseType(typeof(TranscriptionJobResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    [RequestSizeLimit(2L * 1024 * 1024 * 1024)] // 2 GB limit for audio
    public async Task<ActionResult<TranscriptionJobResponse>> UploadAudio(
        IFormFile file,
        [FromForm] string? preferredLanguage = null,
        [FromForm] bool includeTimestamps = true,
        [FromForm] string? modelSize = "Base")
    {
        try
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { error = "No file uploaded" });
            }

            // Validate file extension
            var allowedExtensions = new[] { ".wav", ".mp3", ".m4a", ".flac", ".ogg", ".aac" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                return BadRequest(new { error = $"Unsupported file type. Allowed: {string.Join(", ", allowedExtensions)}" });
            }

            // Validate file size
            if (file.Length > 2L * 1024 * 1024 * 1024) // 2 GB
            {
                return BadRequest(new { error = "File size exceeds 2 GB limit" });
            }

            _logger.LogInformation("Uploading audio file: {FileName}, Size: {Size} MB", 
                file.FileName, file.Length / (1024.0 * 1024.0));

            // Generate job ID
            var jobId = Guid.NewGuid();

            // Save uploaded file
            var audioPath = Path.Combine(_storageSettings.AudioPath, $"{jobId}{extension}");
            using (var stream = new FileStream(audioPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            _logger.LogInformation("Audio file saved to: {AudioPath}", audioPath);

            // Parse model size
            var parsedModelSize = Enum.TryParse<WhisperModelSize>(modelSize ?? "Base", ignoreCase: true, out var size)
                ? size
                : WhisperModelSize.Base;

            // Create transcription options using the constructor
            var options = new TranscriptionOptions(
                preferredLanguage: preferredLanguage,
                includeTimestamps: includeTimestamps,
                modelSize: parsedModelSize);

            // Create metadata
            var metadata = new VideoMetadata(
                title: Path.GetFileNameWithoutExtension(file.FileName),
                duration: TimeSpan.Zero, // Will be determined during processing
                author: "Uploaded",
                uploadDate: DateTime.UtcNow);

            // Note: Audio file-based transcription not yet fully implemented via IJobService
            _logger.LogWarning("Audio file-based transcription not yet fully implemented. Job {JobId} created but may need additional setup.", jobId);

            // Enqueue the background job
            var hangfireJobId = _backgroundJobClient.Enqueue<TranscriptionPipelineJob>(
                pipeline => pipeline.ExecutePipelineAsync(jobId, CancellationToken.None));

            _logger.LogInformation("Transcription job created with ID: {JobId}, Hangfire Job ID: {HangfireJobId}", 
                jobId, hangfireJobId);

            // Get the job details to return
            var jobStatus = await _jobService.GetJobStatusAsync(jobId);

            return CreatedAtAction(
                nameof(GetTranscription),
                new { jobId = jobId },
                jobStatus);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create transcription job from uploaded audio");
            return StatusCode(500, new { error = "An error occurred while processing the uploaded audio" });
        }
    }

    /// <summary>
    /// Create a new transcription job (legacy endpoint - redirects to YouTube)
    /// </summary>
    /// <param name="request">Transcription request containing video URL and options</param>
    /// <returns>Created job details</returns>
    [HttpPost]
    [ProducesResponseType(typeof(TranscriptionJobResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TranscriptionJobResponse>> CreateTranscription(
        [FromBody] CreateTranscriptionRequest request)
    {
        // Redirect to YouTube endpoint for backward compatibility
        return await CreateYoutubeTranscription(request);
    }

    /// <summary>
    /// Get transcription job status and details
    /// </summary>
    /// <param name="jobId">Job identifier</param>
    /// <returns>Job details including status and progress</returns>
    [HttpGet("{jobId}")]
    [ProducesResponseType(typeof(TranscriptionJobResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TranscriptionJobResponse>> GetTranscription(Guid jobId)
    {
        try
        {
            _logger.LogInformation("Retrieving transcription job: {JobId}", jobId);

            var job = await _jobService.GetJobAsync(jobId);

            if (job == null)
            {
                _logger.LogWarning("Transcription job not found: {JobId}", jobId);
                return NotFound(new { error = $"Job with ID {jobId} not found" });
            }

            return Ok(job);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve transcription job: {JobId}", jobId);
            return StatusCode(500, new { error = "An error occurred while retrieving the job" });
        }
    }

    /// <summary>
    /// Download the generated PDF for a completed transcription job
    /// </summary>
    /// <param name="jobId">Job identifier</param>
    /// <returns>PDF file stream</returns>
    [HttpGet("{jobId}/download")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DownloadPdf(Guid jobId)
    {
        try
        {
            _logger.LogInformation("Download request for job: {JobId}", jobId);

            var job = await _jobService.GetJobAsync(jobId);

            if (job == null)
            {
                _logger.LogWarning("Job not found for download: {JobId}", jobId);
                return NotFound(new { error = $"Job with ID {jobId} not found" });
            }

            if (job.Status != JobStatus.Completed)
            {
                _logger.LogWarning("Job not completed for download: {JobId}, Status: {Status}", jobId, job.Status);
                return BadRequest(new { error = $"Job is not completed. Current status: {job.Status}" });
            }

            if (string.IsNullOrEmpty(job.PdfFilePath) || !System.IO.File.Exists(job.PdfFilePath))
            {
                _logger.LogError("PDF file not found for job: {JobId}, Path: {PdfPath}", jobId, job.PdfFilePath);
                return NotFound(new { error = "PDF file not found" });
            }

            var fileStream = new FileStream(job.PdfFilePath, FileMode.Open, FileAccess.Read);
            var fileName = $"transcription_{jobId}.pdf";

            _logger.LogInformation("Serving PDF download for job: {JobId}", jobId);

            return File(fileStream, "application/pdf", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to download PDF for job: {JobId}", jobId);
            return StatusCode(500, new { error = "An error occurred while downloading the PDF" });
        }
    }

    /// <summary>
    /// Cancel a pending or in-progress transcription job
    /// </summary>
    /// <param name="jobId">Job identifier</param>
    /// <returns>No content on success</returns>
    [HttpDelete("{jobId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CancelTranscription(Guid jobId)
    {
        try
        {
            _logger.LogInformation("Cancel request for job: {JobId}", jobId);

            var job = await _jobService.GetJobAsync(jobId);

            if (job == null)
            {
                _logger.LogWarning("Job not found for cancellation: {JobId}", jobId);
                return NotFound(new { error = $"Job with ID {jobId} not found" });
            }

            if (job.Status == JobStatus.Completed || job.Status == JobStatus.Failed || job.Status == JobStatus.Cancelled)
            {
                _logger.LogWarning("Cannot cancel job in terminal state: {JobId}, Status: {Status}", jobId, job.Status);
                return BadRequest(new { error = $"Cannot cancel job in {job.Status} state" });
            }

            await _jobService.CancelJobAsync(jobId);

            _logger.LogInformation("Job cancelled successfully: {JobId}", jobId);

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cancel job: {JobId}", jobId);
            return StatusCode(500, new { error = "An error occurred while cancelling the job" });
        }
    }
}
