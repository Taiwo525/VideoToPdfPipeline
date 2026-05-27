namespace VideoToPdfPipeline.Domain.Interfaces;

/// <summary>
/// Service interface for cleaning up temporary files and expired jobs.
/// Validates: Requirements 3.3, 4.4, 6.4, 6.5, 10.2, 10.3
/// </summary>
public interface ICleanupService
{
    /// <summary>
    /// Cleans up all temporary files associated with a specific transcription job.
    /// This includes video files, audio files, and intermediate processing files.
    /// </summary>
    /// <param name="jobId">The unique identifier of the job whose files should be cleaned up.</param>
    /// <returns>A task representing the asynchronous cleanup operation.</returns>
    Task CleanupJobFilesAsync(Guid jobId);

    /// <summary>
    /// Cleans up all expired jobs and their associated files.
    /// Jobs are considered expired based on the retention policy (e.g., older than 7 days).
    /// </summary>
    /// <returns>A task representing the asynchronous cleanup operation.</returns>
    Task CleanupExpiredJobsAsync();

    /// <summary>
    /// Deletes a specific file from the file system.
    /// </summary>
    /// <param name="filePath">The path to the file to delete.</param>
    /// <returns>A task representing the asynchronous delete operation.</returns>
    Task DeleteFileAsync(string filePath);
}
