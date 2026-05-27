using VideoToPdfPipeline.Domain.Enums;
using VideoToPdfPipeline.Domain.ValueObjects;

namespace VideoToPdfPipeline.Domain.Entities;

/// <summary>
/// Represents a transcription job entity that tracks the complete lifecycle
/// of converting a video URL to a PDF document.
/// Validates: Requirements 1.5, 2.5, 2.6, 3.3, 4.7, 5.6, 6.4, 7.1, 7.2, 7.3, 7.4, 7.5, 8.5, 10.3, 10.4
/// </summary>
public class TranscriptionJob
{
    /// <summary>
    /// Gets the unique identifier for this transcription job.
    /// </summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// Gets the original video URL submitted for transcription.
    /// </summary>
    public string VideoUrl { get; private set; }

    /// <summary>
    /// Gets the detected video platform.
    /// </summary>
    public VideoPlatform Platform { get; private set; }

    /// <summary>
    /// Gets the current status of the job.
    /// </summary>
    public JobStatus Status { get; private set; }

    /// <summary>
    /// Gets the current processing stage description.
    /// </summary>
    public string? CurrentStage { get; private set; }

    /// <summary>
    /// Gets the progress percentage (0-100).
    /// </summary>
    public int ProgressPercentage { get; private set; }

    #region File Paths

    /// <summary>
    /// Gets the file path to the downloaded video file.
    /// </summary>
    public string? VideoFilePath { get; private set; }

    /// <summary>
    /// Gets the file path to the extracted audio file.
    /// </summary>
    public string? AudioFilePath { get; private set; }

    /// <summary>
    /// Gets the file path to the raw transcript file.
    /// </summary>
    public string? TranscriptFilePath { get; private set; }

    /// <summary>
    /// Gets the file path to the generated PDF file.
    /// </summary>
    public string? PdfFilePath { get; private set; }

    #endregion

    #region Metadata

    /// <summary>
    /// Gets the video metadata extracted during download.
    /// </summary>
    public VideoMetadata? Metadata { get; private set; }

    /// <summary>
    /// Gets the transcription options for this job.
    /// </summary>
    public TranscriptionOptions Options { get; private set; }

    #endregion

    #region Timestamps

    /// <summary>
    /// Gets the date and time when the job was created.
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// Gets the date and time when the job started processing.
    /// </summary>
    public DateTime? StartedAt { get; private set; }

    /// <summary>
    /// Gets the date and time when the job completed (successfully or failed).
    /// </summary>
    public DateTime? CompletedAt { get; private set; }

    /// <summary>
    /// Gets the estimated time remaining for job completion.
    /// </summary>
    public TimeSpan? EstimatedTimeRemaining { get; private set; }

    #endregion

    #region Error Handling

    /// <summary>
    /// Gets the error message if the job failed.
    /// </summary>
    public string? ErrorMessage { get; private set; }

    /// <summary>
    /// Gets the stage at which the job failed.
    /// </summary>
    public string? FailureStage { get; private set; }

    #endregion

    #region Cleanup

    /// <summary>
    /// Gets the date and time when this job and its files should be deleted.
    /// Set to 7 days after completion as per Requirement 6.4.
    /// </summary>
    public DateTime? ExpiresAt { get; private set; }

    #endregion

    /// <summary>
    /// Initializes a new instance of the <see cref="TranscriptionJob"/> class.
    /// Private constructor for EF Core.
    /// </summary>
    private TranscriptionJob()
    {
        VideoUrl = string.Empty;
        Options = TranscriptionOptions.Default();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TranscriptionJob"/> class.
    /// </summary>
    /// <param name="videoUrl">The video URL to transcribe.</param>
    /// <param name="platform">The detected video platform.</param>
    /// <param name="options">The transcription options.</param>
    /// <exception cref="ArgumentException">Thrown when videoUrl is null or whitespace.</exception>
    /// <exception cref="ArgumentNullException">Thrown when options is null.</exception>
    public TranscriptionJob(string videoUrl, VideoPlatform platform, TranscriptionOptions options)
    {
        if (string.IsNullOrWhiteSpace(videoUrl))
        {
            throw new ArgumentException("Video URL cannot be null or whitespace.", nameof(videoUrl));
        }

        if (options == null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        Id = Guid.NewGuid();
        VideoUrl = videoUrl.Trim();
        Platform = platform;
        Status = JobStatus.Pending;
        Options = options;
        CreatedAt = DateTime.UtcNow;
        ProgressPercentage = 0;
    }

    #region Status Transition Methods

    /// <summary>
    /// Starts the job processing.
    /// </summary>
    public void Start()
    {
        if (Status != JobStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot start job in {Status} status. Job must be Pending.");
        }

        StartedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Updates the job status to a new value.
    /// </summary>
    /// <param name="newStatus">The new status.</param>
    /// <param name="stage">Optional stage description.</param>
    /// <exception cref="InvalidOperationException">Thrown when status transition is invalid.</exception>
    public void UpdateStatus(JobStatus newStatus, string? stage = null)
    {
        // Validate status transitions
        if (Status == JobStatus.Completed || Status == JobStatus.Failed || Status == JobStatus.Cancelled)
        {
            throw new InvalidOperationException($"Cannot update status from terminal state {Status}.");
        }

        Status = newStatus;
        CurrentStage = stage;

        // Update progress based on status
        ProgressPercentage = newStatus switch
        {
            JobStatus.Pending => 0,
            JobStatus.Downloading => 10,
            JobStatus.Extracting => 30,
            JobStatus.Transcribing => 50,
            JobStatus.Structuring => 75,
            JobStatus.Generating => 90,
            JobStatus.Completed => 100,
            JobStatus.Failed => ProgressPercentage, // Keep current progress
            JobStatus.Cancelled => ProgressPercentage, // Keep current progress
            _ => ProgressPercentage
        };

        // Set completion time and expiration for terminal states
        if (newStatus == JobStatus.Completed)
        {
            CompletedAt = DateTime.UtcNow;
            // Requirement 6.4: Retain completed PDFs for at least 7 days
            ExpiresAt = DateTime.UtcNow.AddDays(7);
        }
        else if (newStatus == JobStatus.Failed || newStatus == JobStatus.Cancelled)
        {
            CompletedAt = DateTime.UtcNow;
            // Clean up failed/cancelled jobs sooner (1 day)
            ExpiresAt = DateTime.UtcNow.AddDays(1);
        }
    }

    /// <summary>
    /// Updates the job progress percentage.
    /// </summary>
    /// <param name="percentage">The progress percentage (0-100).</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when percentage is not between 0 and 100.</exception>
    public void UpdateProgress(int percentage)
    {
        if (percentage < 0 || percentage > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(percentage), "Progress percentage must be between 0 and 100.");
        }

        ProgressPercentage = percentage;
    }

    /// <summary>
    /// Marks the job as failed with an error message.
    /// </summary>
    /// <param name="errorMessage">The error message describing the failure.</param>
    /// <param name="failureStage">The stage at which the failure occurred.</param>
    /// <exception cref="ArgumentException">Thrown when errorMessage is null or whitespace.</exception>
    public void MarkAsFailed(string errorMessage, string failureStage)
    {
        if (string.IsNullOrWhiteSpace(errorMessage))
        {
            throw new ArgumentException("Error message cannot be null or whitespace.", nameof(errorMessage));
        }

        if (string.IsNullOrWhiteSpace(failureStage))
        {
            throw new ArgumentException("Failure stage cannot be null or whitespace.", nameof(failureStage));
        }

        Status = JobStatus.Failed;
        ErrorMessage = errorMessage.Trim();
        FailureStage = failureStage.Trim();
        CompletedAt = DateTime.UtcNow;
        ExpiresAt = DateTime.UtcNow.AddDays(1); // Clean up failed jobs after 1 day
    }

    /// <summary>
    /// Cancels the job.
    /// </summary>
    public void Cancel()
    {
        if (Status == JobStatus.Completed)
        {
            throw new InvalidOperationException("Cannot cancel a completed job.");
        }

        if (Status == JobStatus.Failed)
        {
            throw new InvalidOperationException("Cannot cancel a failed job.");
        }

        Status = JobStatus.Cancelled;
        CompletedAt = DateTime.UtcNow;
        ExpiresAt = DateTime.UtcNow.AddDays(1); // Clean up cancelled jobs after 1 day
    }

    #endregion

    #region File Path Management

    /// <summary>
    /// Sets the video file path after download.
    /// </summary>
    /// <param name="filePath">The path to the downloaded video file.</param>
    public void SetVideoFilePath(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path cannot be null or whitespace.", nameof(filePath));
        }

        VideoFilePath = filePath.Trim();
    }

    /// <summary>
    /// Sets the audio file path after extraction.
    /// </summary>
    /// <param name="filePath">The path to the extracted audio file.</param>
    public void SetAudioFilePath(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path cannot be null or whitespace.", nameof(filePath));
        }

        AudioFilePath = filePath.Trim();
    }

    /// <summary>
    /// Sets the transcript file path after transcription.
    /// </summary>
    /// <param name="filePath">The path to the transcript file.</param>
    public void SetTranscriptFilePath(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path cannot be null or whitespace.", nameof(filePath));
        }

        TranscriptFilePath = filePath.Trim();
    }

    /// <summary>
    /// Sets the PDF file path after generation.
    /// </summary>
    /// <param name="filePath">The path to the generated PDF file.</param>
    public void SetPdfFilePath(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path cannot be null or whitespace.", nameof(filePath));
        }

        PdfFilePath = filePath.Trim();
    }

    #endregion

    #region Metadata Management

    /// <summary>
    /// Sets the video metadata after download.
    /// </summary>
    /// <param name="metadata">The video metadata.</param>
    public void SetMetadata(VideoMetadata metadata)
    {
        Metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
    }

    /// <summary>
    /// Sets the estimated time remaining for job completion.
    /// </summary>
    /// <param name="timeRemaining">The estimated time remaining.</param>
    public void SetEstimatedTimeRemaining(TimeSpan timeRemaining)
    {
        if (timeRemaining < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeRemaining), "Estimated time remaining cannot be negative.");
        }

        EstimatedTimeRemaining = timeRemaining;
    }

    #endregion

    #region Query Methods

    /// <summary>
    /// Determines whether the job is in a terminal state (Completed, Failed, or Cancelled).
    /// </summary>
    /// <returns>True if the job is in a terminal state; otherwise, false.</returns>
    public bool IsTerminal()
    {
        return Status == JobStatus.Completed || Status == JobStatus.Failed || Status == JobStatus.Cancelled;
    }

    /// <summary>
    /// Determines whether the job is currently processing.
    /// </summary>
    /// <returns>True if the job is processing; otherwise, false.</returns>
    public bool IsProcessing()
    {
        return Status == JobStatus.Downloading
            || Status == JobStatus.Extracting
            || Status == JobStatus.Transcribing
            || Status == JobStatus.Structuring
            || Status == JobStatus.Generating;
    }

    /// <summary>
    /// Determines whether the job has expired and should be cleaned up.
    /// </summary>
    /// <returns>True if the job has expired; otherwise, false.</returns>
    public bool IsExpired()
    {
        return ExpiresAt.HasValue && DateTime.UtcNow >= ExpiresAt.Value;
    }

    /// <summary>
    /// Gets the total processing time for the job.
    /// </summary>
    /// <returns>The processing time, or null if the job hasn't started or completed.</returns>
    public TimeSpan? GetProcessingTime()
    {
        if (!StartedAt.HasValue || !CompletedAt.HasValue)
        {
            return null;
        }

        return CompletedAt.Value - StartedAt.Value;
    }

    #endregion
}
