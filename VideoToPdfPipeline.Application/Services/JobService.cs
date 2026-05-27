using Microsoft.Extensions.Logging;
using VideoToPdfPipeline.Application.DTOs;
using VideoToPdfPipeline.Application.Interfaces;
using VideoToPdfPipeline.Domain.Entities;
using VideoToPdfPipeline.Domain.Enums;
using VideoToPdfPipeline.Domain.Interfaces;
using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Application.Services;

/// <summary>
/// Service implementation for managing transcription job lifecycle operations.
/// Provides methods for creating, querying, updating, and managing transcription jobs.
/// Validates: Requirements 1.5, 7.1, 7.2, 7.3, 7.4, 7.5, 8.5
/// </summary>
public class JobService : IJobService
{
    private readonly IJobRepository _jobRepository;
    private readonly IValidationService _validationService;
    private readonly ILogger<JobService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="JobService"/> class.
    /// </summary>
    /// <param name="jobRepository">The job repository for data persistence.</param>
    /// <param name="validationService">The validation service for URL validation.</param>
    /// <param name="logger">The logger for diagnostic information.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    public JobService(
        IJobRepository jobRepository,
        IValidationService validationService,
        ILogger<JobService> logger)
    {
        _jobRepository = jobRepository ?? throw new ArgumentNullException(nameof(jobRepository));
        _validationService = validationService ?? throw new ArgumentNullException(nameof(validationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Creates a new transcription job with the specified video URL and options.
    /// Validates: Requirement 1.5
    /// </summary>
    /// <param name="videoUrl">The video URL to transcribe.</param>
    /// <param name="options">The transcription configuration options.</param>
    /// <returns>The unique identifier (GUID) of the created job.</returns>
    /// <exception cref="ArgumentException">Thrown when videoUrl is null, whitespace, or invalid.</exception>
    /// <exception cref="ArgumentNullException">Thrown when options is null.</exception>
    public async Task<Guid> CreateJobAsync(string videoUrl, TranscriptionOptionsDto options)
    {
        // Validate input parameters
        if (string.IsNullOrWhiteSpace(videoUrl))
        {
            _logger.LogWarning("CreateJobAsync called with null or empty videoUrl");
            throw new ArgumentException("Video URL cannot be null or whitespace.", nameof(videoUrl));
        }

        if (options == null)
        {
            _logger.LogWarning("CreateJobAsync called with null options");
            throw new ArgumentNullException(nameof(options));
        }

        _logger.LogInformation("Creating transcription job for URL: {VideoUrl}", videoUrl);

        // Validate URL format and platform support
        var validationResult = _validationService.ValidateUrl(videoUrl);
        if (!validationResult.IsValid)
        {
            _logger.LogWarning("URL validation failed for {VideoUrl}: {ErrorMessage}", videoUrl, validationResult.ErrorMessage);
            throw new ArgumentException(validationResult.ErrorMessage ?? "Invalid video URL.", nameof(videoUrl));
        }

        // Normalize the URL
        var normalizedUrl = _validationService.NormalizeUrl(videoUrl);
        _logger.LogDebug("Normalized URL from {OriginalUrl} to {NormalizedUrl}", videoUrl, normalizedUrl);

        // Map DTO to domain value object
        var transcriptionOptions = new TranscriptionOptions(
            preferredLanguage: options.PreferredLanguage,
            includeTimestamps: options.IncludeTimestamps,
            modelSize: options.ModelSize);

        // Create the job entity
        var job = new TranscriptionJob(
            videoUrl: normalizedUrl,
            platform: validationResult.Platform,
            options: transcriptionOptions);

        // Persist the job
        await _jobRepository.AddAsync(job);
        await _jobRepository.SaveChangesAsync();

        _logger.LogInformation("Successfully created transcription job {JobId} for URL: {VideoUrl}", job.Id, normalizedUrl);

        return job.Id;
    }

    /// <summary>
    /// Retrieves a transcription job by its unique identifier.
    /// Validates: Requirement 7.3
    /// </summary>
    /// <param name="jobId">The unique identifier of the job to retrieve.</param>
    /// <returns>The transcription job entity, or null if not found.</returns>
    public async Task<TranscriptionJob?> GetJobAsync(Guid jobId)
    {
        _logger.LogDebug("Retrieving job {JobId}", jobId);

        var job = await _jobRepository.GetByIdAsync(jobId);

        if (job == null)
        {
            _logger.LogWarning("Job {JobId} not found", jobId);
        }
        else
        {
            _logger.LogDebug("Successfully retrieved job {JobId} with status {Status}", jobId, job.Status);
        }

        return job;
    }

    /// <summary>
    /// Retrieves the current status and details of a transcription job.
    /// Validates: Requirements 7.1, 7.2, 7.3, 7.4, 7.5
    /// </summary>
    /// <param name="jobId">The unique identifier of the job to query.</param>
    /// <returns>A response DTO containing job status, progress, timestamps, and error information.</returns>
    /// <exception cref="KeyNotFoundException">Thrown when the job with the specified ID does not exist.</exception>
    public async Task<TranscriptionJobResponse> GetJobStatusAsync(Guid jobId)
    {
        _logger.LogDebug("Retrieving job status for {JobId}", jobId);

        var job = await _jobRepository.GetByIdAsync(jobId);

        if (job == null)
        {
            _logger.LogWarning("Job {JobId} not found when retrieving status", jobId);
            throw new KeyNotFoundException($"Transcription job with ID {jobId} was not found.");
        }

        _logger.LogDebug("Successfully retrieved status for job {JobId}: {Status}", jobId, job.Status);

        return TranscriptionJobResponse.FromEntity(job);
    }

    /// <summary>
    /// Updates the status of a transcription job.
    /// Validates: Requirements 7.1, 7.2
    /// </summary>
    /// <param name="jobId">The unique identifier of the job to update.</param>
    /// <param name="status">The new status to set.</param>
    /// <param name="stage">Optional human-readable description of the current processing stage.</param>
    /// <exception cref="KeyNotFoundException">Thrown when the job with the specified ID does not exist.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the status transition is invalid.</exception>
    public async Task UpdateJobStatusAsync(Guid jobId, JobStatus status, string? stage = null)
    {
        _logger.LogInformation("Updating job {JobId} status to {Status} with stage: {Stage}", jobId, status, stage ?? "N/A");

        var job = await _jobRepository.GetByIdAsync(jobId);

        if (job == null)
        {
            _logger.LogWarning("Job {JobId} not found when updating status", jobId);
            throw new KeyNotFoundException($"Transcription job with ID {jobId} was not found.");
        }

        try
        {
            // If transitioning to a processing state for the first time, mark as started.
            // Start() must be called while the job is still Pending — before UpdateStatus()
            // advances the status, otherwise Start() will reject the non-Pending state.
            if (job.StartedAt == null && status != JobStatus.Pending && job.Status == JobStatus.Pending)
            {
                job.Start();
            }

            // Validate status transition and update
            job.UpdateStatus(status, stage);

            await _jobRepository.UpdateAsync(job);
            await _jobRepository.SaveChangesAsync();

            _logger.LogInformation("Successfully updated job {JobId} to status {Status}", jobId, status);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Invalid status transition for job {JobId} from {CurrentStatus} to {NewStatus}",
                jobId, job.Status, status);
            throw;
        }
    }

    /// <summary>
    /// Updates the progress percentage of a transcription job.
    /// Validates: Requirement 7.3
    /// </summary>
    /// <param name="jobId">The unique identifier of the job to update.</param>
    /// <param name="percentage">The progress percentage (0-100).</param>
    /// <exception cref="KeyNotFoundException">Thrown when the job with the specified ID does not exist.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when percentage is not between 0 and 100.</exception>
    public async Task UpdateJobProgressAsync(Guid jobId, int percentage)
    {
        _logger.LogDebug("Updating job {JobId} progress to {Percentage}%", jobId, percentage);

        var job = await _jobRepository.GetByIdAsync(jobId);

        if (job == null)
        {
            _logger.LogWarning("Job {JobId} not found when updating progress", jobId);
            throw new KeyNotFoundException($"Transcription job with ID {jobId} was not found.");
        }

        try
        {
            job.UpdateProgress(percentage);

            await _jobRepository.UpdateAsync(job);
            await _jobRepository.SaveChangesAsync();

            _logger.LogDebug("Successfully updated job {JobId} progress to {Percentage}%", jobId, percentage);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            _logger.LogError(ex, "Invalid progress percentage {Percentage} for job {JobId}", percentage, jobId);
            throw;
        }
    }

    /// <summary>
    /// Marks a transcription job as failed with an error message and failure stage.
    /// Validates: Requirements 7.4, 8.5
    /// </summary>
    /// <param name="jobId">The unique identifier of the job to mark as failed.</param>
    /// <param name="errorMessage">The error message describing the failure.</param>
    /// <param name="failureStage">The stage at which the failure occurred (e.g., "Download", "Transcription").</param>
    /// <exception cref="KeyNotFoundException">Thrown when the job with the specified ID does not exist.</exception>
    /// <exception cref="ArgumentException">Thrown when errorMessage or failureStage is null or whitespace.</exception>
    public async Task SetJobErrorAsync(Guid jobId, string errorMessage, string failureStage)
    {
        if (string.IsNullOrWhiteSpace(errorMessage))
        {
            _logger.LogWarning("SetJobErrorAsync called with null or empty errorMessage for job {JobId}", jobId);
            throw new ArgumentException("Error message cannot be null or whitespace.", nameof(errorMessage));
        }

        if (string.IsNullOrWhiteSpace(failureStage))
        {
            _logger.LogWarning("SetJobErrorAsync called with null or empty failureStage for job {JobId}", jobId);
            throw new ArgumentException("Failure stage cannot be null or whitespace.", nameof(failureStage));
        }

        _logger.LogError("Marking job {JobId} as failed at stage {FailureStage}: {ErrorMessage}",
            jobId, failureStage, errorMessage);

        var job = await _jobRepository.GetByIdAsync(jobId);

        if (job == null)
        {
            _logger.LogWarning("Job {JobId} not found when setting error", jobId);
            throw new KeyNotFoundException($"Transcription job with ID {jobId} was not found.");
        }

        try
        {
            job.MarkAsFailed(errorMessage, failureStage);

            await _jobRepository.UpdateAsync(job);
            await _jobRepository.SaveChangesAsync();

            _logger.LogInformation("Successfully marked job {JobId} as failed", jobId);
        }
        catch (ArgumentException ex)
        {
            _logger.LogError(ex, "Error marking job {JobId} as failed", jobId);
            throw;
        }
    }

    /// <summary>
    /// Cancels a pending or in-progress transcription job.
    /// Validates: Requirement 7.1
    /// </summary>
    /// <param name="jobId">The unique identifier of the job to cancel.</param>
    /// <returns>True if the job was successfully cancelled; false if the job was already in a terminal state.</returns>
    /// <exception cref="KeyNotFoundException">Thrown when the job with the specified ID does not exist.</exception>
    public async Task<bool> CancelJobAsync(Guid jobId)
    {
        _logger.LogInformation("Attempting to cancel job {JobId}", jobId);

        var job = await _jobRepository.GetByIdAsync(jobId);

        if (job == null)
        {
            _logger.LogWarning("Job {JobId} not found when attempting to cancel", jobId);
            throw new KeyNotFoundException($"Transcription job with ID {jobId} was not found.");
        }

        // Check if job is already in a terminal state
        if (job.IsTerminal())
        {
            _logger.LogInformation("Job {JobId} is already in terminal state {Status}, cannot cancel", jobId, job.Status);
            return false;
        }

        try
        {
            job.Cancel();

            await _jobRepository.UpdateAsync(job);
            await _jobRepository.SaveChangesAsync();

            _logger.LogInformation("Successfully cancelled job {JobId}", jobId);
            return true;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Error cancelling job {JobId}", jobId);
            throw;
        }
    }

    /// <summary>
    /// Retrieves all transcription jobs that have expired and should be cleaned up.
    /// Jobs are considered expired based on their ExpiresAt timestamp.
    /// Validates: Requirement 8.5
    /// </summary>
    /// <param name="olderThan">The cutoff date/time. Jobs with ExpiresAt before this time are considered expired.</param>
    /// <returns>A list of expired transcription jobs.</returns>
    public async Task<List<TranscriptionJob>> GetExpiredJobsAsync(DateTime olderThan)
    {
        _logger.LogDebug("Retrieving expired jobs older than {OlderThan}", olderThan);

        var expiredJobs = await _jobRepository.GetExpiredJobsAsync(olderThan);

        _logger.LogInformation("Found {Count} expired jobs older than {OlderThan}", expiredJobs.Count, olderThan);

        return expiredJobs;
    }
}
