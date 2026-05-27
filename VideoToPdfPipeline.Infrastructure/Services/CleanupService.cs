using Microsoft.Extensions.Logging;
using VideoToPdfPipeline.Domain.Interfaces;

namespace VideoToPdfPipeline.Infrastructure.Services;

/// <summary>
/// Service implementation for cleaning up temporary files and expired jobs.
/// Handles safe deletion of job-related files and expired job cleanup.
/// Validates: Requirements 3.3, 4.4, 6.4, 6.5, 10.2, 10.3
/// </summary>
public class CleanupService : ICleanupService
{
    private readonly IJobRepository _jobRepository;
    private readonly ILogger<CleanupService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CleanupService"/> class.
    /// </summary>
    /// <param name="jobRepository">The job repository for accessing job data.</param>
    /// <param name="logger">The logger instance for logging operations.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    public CleanupService(
        IJobRepository jobRepository,
        ILogger<CleanupService> logger)
    {
        _jobRepository = jobRepository ?? throw new ArgumentNullException(nameof(jobRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Cleans up all temporary files associated with a specific transcription job.
    /// This includes video files, audio files, transcript files, and PDF files.
    /// Validates: Requirements 3.3, 4.4, 10.2, 10.3
    /// </summary>
    /// <param name="jobId">The unique identifier of the job whose files should be cleaned up.</param>
    /// <returns>A task representing the asynchronous cleanup operation.</returns>
    public async Task CleanupJobFilesAsync(Guid jobId)
    {
        _logger.LogInformation("Starting cleanup for job {JobId}", jobId);

        try
        {
            // Retrieve the job to get file paths
            var job = await _jobRepository.GetByIdAsync(jobId);

            if (job == null)
            {
                _logger.LogWarning("Job {JobId} not found during cleanup. It may have already been deleted.", jobId);
                return;
            }

            int filesDeleted = 0;
            int filesFailed = 0;

            // Delete video file if exists (Requirement 3.3)
            if (!string.IsNullOrWhiteSpace(job.VideoFilePath))
            {
                try
                {
                    await DeleteFileAsync(job.VideoFilePath);
                    filesDeleted++;
                    _logger.LogDebug("Deleted video file for job {JobId}: {FilePath}", jobId, job.VideoFilePath);
                }
                catch (Exception ex)
                {
                    filesFailed++;
                    _logger.LogWarning(ex, "Failed to delete video file for job {JobId}: {FilePath}", jobId, job.VideoFilePath);
                }
            }

            // Delete audio file if exists (Requirement 4.4)
            if (!string.IsNullOrWhiteSpace(job.AudioFilePath))
            {
                try
                {
                    await DeleteFileAsync(job.AudioFilePath);
                    filesDeleted++;
                    _logger.LogDebug("Deleted audio file for job {JobId}: {FilePath}", jobId, job.AudioFilePath);
                }
                catch (Exception ex)
                {
                    filesFailed++;
                    _logger.LogWarning(ex, "Failed to delete audio file for job {JobId}: {FilePath}", jobId, job.AudioFilePath);
                }
            }

            // Delete transcript file if exists (Requirement 10.2)
            if (!string.IsNullOrWhiteSpace(job.TranscriptFilePath))
            {
                try
                {
                    await DeleteFileAsync(job.TranscriptFilePath);
                    filesDeleted++;
                    _logger.LogDebug("Deleted transcript file for job {JobId}: {FilePath}", jobId, job.TranscriptFilePath);
                }
                catch (Exception ex)
                {
                    filesFailed++;
                    _logger.LogWarning(ex, "Failed to delete transcript file for job {JobId}: {FilePath}", jobId, job.TranscriptFilePath);
                }
            }

            // Delete PDF file if exists (Requirement 6.4, 10.2)
            if (!string.IsNullOrWhiteSpace(job.PdfFilePath))
            {
                try
                {
                    await DeleteFileAsync(job.PdfFilePath);
                    filesDeleted++;
                    _logger.LogDebug("Deleted PDF file for job {JobId}: {FilePath}", jobId, job.PdfFilePath);
                }
                catch (Exception ex)
                {
                    filesFailed++;
                    _logger.LogWarning(ex, "Failed to delete PDF file for job {JobId}: {FilePath}", jobId, job.PdfFilePath);
                }
            }

            _logger.LogInformation(
                "Cleanup completed for job {JobId}. Files deleted: {FilesDeleted}, Files failed: {FilesFailed}",
                jobId, filesDeleted, filesFailed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during cleanup for job {JobId}", jobId);
            throw;
        }
    }

    /// <summary>
    /// Cleans up all expired jobs and their associated files.
    /// Jobs are considered expired based on the retention policy (e.g., older than 7 days for completed jobs).
    /// Validates: Requirements 6.4, 6.5, 10.2, 10.3
    /// </summary>
    /// <returns>A task representing the asynchronous cleanup operation.</returns>
    public async Task CleanupExpiredJobsAsync()
    {
        _logger.LogInformation("Starting cleanup of expired jobs");

        try
        {
            // Get all expired jobs (Requirement 6.4 - PDFs retained for at least 7 days)
            var expiredJobs = await _jobRepository.GetExpiredJobsAsync(DateTime.UtcNow);

            if (expiredJobs.Count == 0)
            {
                _logger.LogInformation("No expired jobs found for cleanup");
                return;
            }

            _logger.LogInformation("Found {Count} expired jobs to clean up", expiredJobs.Count);

            int jobsDeleted = 0;
            int jobsFailed = 0;

            foreach (var job in expiredJobs)
            {
                try
                {
                    _logger.LogDebug(
                        "Cleaning up expired job {JobId} (Status: {Status}, Expired: {ExpiresAt})",
                        job.Id, job.Status, job.ExpiresAt);

                    // Delete all associated files (Requirement 10.2, 10.3)
                    await CleanupJobFilesAsync(job.Id);

                    // Delete the job record from the database
                    await _jobRepository.DeleteAsync(job);
                    await _jobRepository.SaveChangesAsync();

                    jobsDeleted++;
                    _logger.LogInformation("Successfully deleted expired job {JobId}", job.Id);
                }
                catch (Exception ex)
                {
                    jobsFailed++;
                    _logger.LogError(ex, "Failed to clean up expired job {JobId}", job.Id);
                    // Continue with next job even if this one fails
                }
            }

            _logger.LogInformation(
                "Expired jobs cleanup completed. Jobs deleted: {JobsDeleted}, Jobs failed: {JobsFailed}",
                jobsDeleted, jobsFailed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during expired jobs cleanup");
            throw;
        }
    }

    /// <summary>
    /// Deletes a specific file from the file system with safe error handling.
    /// Validates: Requirements 10.2, 10.3
    /// </summary>
    /// <param name="filePath">The path to the file to delete.</param>
    /// <returns>A task representing the asynchronous delete operation.</returns>
    public async Task DeleteFileAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            _logger.LogWarning("DeleteFileAsync called with null or empty file path");
            return;
        }

        try
        {
            // Check if file exists before attempting deletion
            if (!File.Exists(filePath))
            {
                _logger.LogDebug("File does not exist, skipping deletion: {FilePath}", filePath);
                return;
            }

            // Get file info for logging
            var fileInfo = new FileInfo(filePath);
            var fileSize = fileInfo.Length;

            // Delete the file
            await Task.Run(() => File.Delete(filePath));

            _logger.LogInformation(
                "Successfully deleted file: {FilePath} (Size: {FileSize} bytes)",
                filePath, fileSize);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Access denied when attempting to delete file: {FilePath}", filePath);
            throw;
        }
        catch (IOException ex)
        {
            _logger.LogError(ex, "I/O error when attempting to delete file: {FilePath}", filePath);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error when attempting to delete file: {FilePath}", filePath);
            throw;
        }
    }

    /// <summary>
    /// Helper method to check if a directory exists.
    /// </summary>
    /// <param name="directoryPath">The path to the directory to check.</param>
    /// <returns>True if the directory exists; otherwise, false.</returns>
    private bool DirectoryExists(string directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            return false;
        }

        try
        {
            return Directory.Exists(directoryPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error checking if directory exists: {DirectoryPath}", directoryPath);
            return false;
        }
    }
}
