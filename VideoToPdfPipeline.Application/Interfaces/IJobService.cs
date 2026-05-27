using VideoToPdfPipeline.Application.DTOs;
using VideoToPdfPipeline.Domain.Entities;
using VideoToPdfPipeline.Domain.Enums;

namespace VideoToPdfPipeline.Application.Interfaces;

/// <summary>
/// Service interface for managing transcription job lifecycle operations.
/// Provides methods for creating, querying, updating, and managing transcription jobs.
/// Validates: Requirements 1.5, 7.1, 7.2, 7.3, 7.4, 7.5, 8.5
/// </summary>
public interface IJobService
{
    /// <summary>
    /// Creates a new transcription job with the specified video URL and options.
    /// Validates: Requirement 1.5
    /// </summary>
    /// <param name="videoUrl">The video URL to transcribe.</param>
    /// <param name="options">The transcription configuration options.</param>
    /// <returns>The unique identifier (GUID) of the created job.</returns>
    /// <exception cref="ArgumentException">Thrown when videoUrl is null or whitespace.</exception>
    /// <exception cref="ArgumentNullException">Thrown when options is null.</exception>
    Task<Guid> CreateJobAsync(string videoUrl, TranscriptionOptionsDto options);

    /// <summary>
    /// Retrieves a transcription job by its unique identifier.
    /// Validates: Requirement 7.3
    /// </summary>
    /// <param name="jobId">The unique identifier of the job to retrieve.</param>
    /// <returns>The transcription job entity, or null if not found.</returns>
    Task<TranscriptionJob?> GetJobAsync(Guid jobId);

    /// <summary>
    /// Retrieves the current status and details of a transcription job.
    /// Validates: Requirements 7.1, 7.2, 7.3, 7.4, 7.5
    /// </summary>
    /// <param name="jobId">The unique identifier of the job to query.</param>
    /// <returns>A response DTO containing job status, progress, timestamps, and error information.</returns>
    /// <exception cref="KeyNotFoundException">Thrown when the job with the specified ID does not exist.</exception>
    Task<TranscriptionJobResponse> GetJobStatusAsync(Guid jobId);

    /// <summary>
    /// Updates the status of a transcription job.
    /// Validates: Requirements 7.1, 7.2
    /// </summary>
    /// <param name="jobId">The unique identifier of the job to update.</param>
    /// <param name="status">The new status to set.</param>
    /// <param name="stage">Optional human-readable description of the current processing stage.</param>
    /// <exception cref="KeyNotFoundException">Thrown when the job with the specified ID does not exist.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the status transition is invalid.</exception>
    Task UpdateJobStatusAsync(Guid jobId, JobStatus status, string? stage = null);

    /// <summary>
    /// Updates the progress percentage of a transcription job.
    /// Validates: Requirement 7.3
    /// </summary>
    /// <param name="jobId">The unique identifier of the job to update.</param>
    /// <param name="percentage">The progress percentage (0-100).</param>
    /// <exception cref="KeyNotFoundException">Thrown when the job with the specified ID does not exist.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when percentage is not between 0 and 100.</exception>
    Task UpdateJobProgressAsync(Guid jobId, int percentage);

    /// <summary>
    /// Marks a transcription job as failed with an error message and failure stage.
    /// Validates: Requirements 7.4, 8.5
    /// </summary>
    /// <param name="jobId">The unique identifier of the job to mark as failed.</param>
    /// <param name="errorMessage">The error message describing the failure.</param>
    /// <param name="failureStage">The stage at which the failure occurred (e.g., "Download", "Transcription").</param>
    /// <exception cref="KeyNotFoundException">Thrown when the job with the specified ID does not exist.</exception>
    /// <exception cref="ArgumentException">Thrown when errorMessage or failureStage is null or whitespace.</exception>
    Task SetJobErrorAsync(Guid jobId, string errorMessage, string failureStage);

    /// <summary>
    /// Cancels a pending or in-progress transcription job.
    /// Validates: Requirement 7.1
    /// </summary>
    /// <param name="jobId">The unique identifier of the job to cancel.</param>
    /// <returns>True if the job was successfully cancelled; false if the job was already in a terminal state.</returns>
    /// <exception cref="KeyNotFoundException">Thrown when the job with the specified ID does not exist.</exception>
    Task<bool> CancelJobAsync(Guid jobId);

    /// <summary>
    /// Retrieves all transcription jobs that have expired and should be cleaned up.
    /// Jobs are considered expired based on their ExpiresAt timestamp.
    /// Validates: Requirement 8.5
    /// </summary>
    /// <param name="olderThan">The cutoff date/time. Jobs with ExpiresAt before this time are considered expired.</param>
    /// <returns>A list of expired transcription jobs.</returns>
    Task<List<TranscriptionJob>> GetExpiredJobsAsync(DateTime olderThan);
}
