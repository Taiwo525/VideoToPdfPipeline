using VideoToPdfPipeline.Domain.Entities;
using VideoToPdfPipeline.Domain.Enums;

namespace VideoToPdfPipeline.Application.DTOs;

/// <summary>
/// Data Transfer Object representing the response for a transcription job query.
/// Contains job status, progress, timestamps, and error information.
/// Validates: Requirements 7.1, 7.2, 7.3, 7.4, 7.5
/// </summary>
public class TranscriptionJobResponse
{
    /// <summary>
    /// Gets or sets the unique identifier for the transcription job.
    /// </summary>
    public Guid JobId { get; set; }

    /// <summary>
    /// Gets or sets the original video URL submitted for transcription.
    /// </summary>
    public string VideoUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current status of the job.
    /// Possible values: Pending, Downloading, Extracting, Transcribing, Structuring, Generating, Completed, Failed, Cancelled.
    /// Validates: Requirement 7.1
    /// </summary>
    public JobStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the current processing stage description.
    /// Provides human-readable context about what the job is currently doing.
    /// Validates: Requirement 7.2
    /// </summary>
    public string? CurrentStage { get; set; }

    /// <summary>
    /// Gets or sets the progress percentage (0-100).
    /// Indicates how far along the job is in the processing pipeline.
    /// Validates: Requirement 7.3
    /// </summary>
    public int ProgressPercentage { get; set; }

    /// <summary>
    /// Gets or sets the date and time when the job was created (UTC).
    /// Validates: Requirement 7.3
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the date and time when the job started processing (UTC).
    /// Null if the job hasn't started yet.
    /// </summary>
    public DateTime? StartedAt { get; set; }

    /// <summary>
    /// Gets or sets the date and time when the job completed (UTC).
    /// Null if the job is still processing.
    /// Validates: Requirement 7.3
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Gets or sets the estimated time remaining for job completion.
    /// Null if estimation is not available or job is completed.
    /// Validates: Requirement 7.5
    /// </summary>
    public TimeSpan? EstimatedTimeRemaining { get; set; }

    /// <summary>
    /// Gets or sets the error message if the job failed.
    /// Null if the job has not failed.
    /// Validates: Requirement 7.4
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets the stage at which the job failed.
    /// Null if the job has not failed.
    /// Validates: Requirement 7.4
    /// </summary>
    public string? FailureStage { get; set; }

    /// <summary>
    /// Gets or sets the date and time when the job and its files will expire (UTC).
    /// Completed jobs expire after 7 days, failed/cancelled jobs after 1 day.
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Gets or sets the total processing time for the job.
    /// Null if the job hasn't started or completed yet.
    /// </summary>
    public TimeSpan? ProcessingTime { get; set; }

    /// <summary>
    /// Maps a TranscriptionJob domain entity to a TranscriptionJobResponse DTO.
    /// </summary>
    /// <param name="job">The domain entity to map from.</param>
    /// <returns>A new TranscriptionJobResponse DTO populated with data from the entity.</returns>
    /// <exception cref="ArgumentNullException">Thrown when job is null.</exception>
    public static TranscriptionJobResponse FromEntity(TranscriptionJob job)
    {
        if (job == null)
        {
            throw new ArgumentNullException(nameof(job));
        }

        return new TranscriptionJobResponse
        {
            JobId = job.Id,
            VideoUrl = job.VideoUrl,
            Status = job.Status,
            CurrentStage = job.CurrentStage,
            ProgressPercentage = job.ProgressPercentage,
            CreatedAt = job.CreatedAt,
            StartedAt = job.StartedAt,
            CompletedAt = job.CompletedAt,
            EstimatedTimeRemaining = job.EstimatedTimeRemaining,
            ErrorMessage = job.ErrorMessage,
            FailureStage = job.FailureStage,
            ExpiresAt = job.ExpiresAt,
            ProcessingTime = job.GetProcessingTime()
        };
    }

    /// <summary>
    /// Maps a collection of TranscriptionJob domain entities to TranscriptionJobResponse DTOs.
    /// </summary>
    /// <param name="jobs">The collection of domain entities to map from.</param>
    /// <returns>A list of TranscriptionJobResponse DTOs.</returns>
    /// <exception cref="ArgumentNullException">Thrown when jobs is null.</exception>
    public static List<TranscriptionJobResponse> FromEntities(IEnumerable<TranscriptionJob> jobs)
    {
        if (jobs == null)
        {
            throw new ArgumentNullException(nameof(jobs));
        }

        return jobs.Select(FromEntity).ToList();
    }
}
