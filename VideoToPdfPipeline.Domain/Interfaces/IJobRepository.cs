using VideoToPdfPipeline.Domain.Entities;

namespace VideoToPdfPipeline.Domain.Interfaces;

/// <summary>
/// Repository interface for managing transcription job data persistence.
/// Provides CRUD operations and specialized queries for job management.
/// Validates: Requirements 7.1, 7.2, 7.3, 7.4, 7.5, 8.5
/// </summary>
public interface IJobRepository
{
    /// <summary>
    /// Adds a new transcription job to the repository.
    /// </summary>
    /// <param name="job">The transcription job to add.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task AddAsync(TranscriptionJob job);

    /// <summary>
    /// Retrieves a transcription job by its unique identifier.
    /// </summary>
    /// <param name="jobId">The unique identifier of the job.</param>
    /// <returns>The transcription job, or null if not found.</returns>
    Task<TranscriptionJob?> GetByIdAsync(Guid jobId);

    /// <summary>
    /// Updates an existing transcription job in the repository.
    /// </summary>
    /// <param name="job">The transcription job with updated values.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task UpdateAsync(TranscriptionJob job);

    /// <summary>
    /// Deletes a transcription job from the repository.
    /// </summary>
    /// <param name="job">The transcription job to delete.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task DeleteAsync(TranscriptionJob job);

    /// <summary>
    /// Retrieves all transcription jobs that have expired and should be cleaned up.
    /// </summary>
    /// <param name="olderThan">The cutoff date/time. Jobs with ExpiresAt before this time are considered expired.</param>
    /// <returns>A list of expired transcription jobs.</returns>
    Task<List<TranscriptionJob>> GetExpiredJobsAsync(DateTime olderThan);

    /// <summary>
    /// Saves all pending changes to the underlying data store.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task SaveChangesAsync();
}
