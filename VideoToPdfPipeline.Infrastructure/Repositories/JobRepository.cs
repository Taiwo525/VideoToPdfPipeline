using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VideoToPdfPipeline.Domain.Entities;
using VideoToPdfPipeline.Domain.Interfaces;
using VideoToPdfPipeline.Infrastructure.Data;

namespace VideoToPdfPipeline.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for managing transcription job data persistence using Entity Framework Core.
/// Provides CRUD operations, specialized queries, and comprehensive error handling.
/// Validates: Requirements 7.1, 7.2, 7.3, 7.4, 7.5
/// </summary>
public class JobRepository : IJobRepository
{
    private readonly TranscriptionDbContext _context;
    private readonly ILogger<JobRepository> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="JobRepository"/> class.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="logger">The logger instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when context or logger is null.</exception>
    public JobRepository(TranscriptionDbContext context, ILogger<JobRepository> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Adds a new transcription job to the repository.
    /// Validates: Requirement 7.1 - Track job status
    /// </summary>
    /// <param name="job">The transcription job to add.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when job is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when a job with the same ID already exists.</exception>
    public async Task AddAsync(TranscriptionJob job)
    {
        if (job == null)
        {
            throw new ArgumentNullException(nameof(job), "Job cannot be null.");
        }

        try
        {
            _logger.LogInformation("Adding new transcription job with ID: {JobId}", job.Id);

            // Check if job already exists
            var existingJob = await _context.TranscriptionJobs
                .AsNoTracking()
                .FirstOrDefaultAsync(j => j.Id == job.Id);

            if (existingJob != null)
            {
                _logger.LogError("Job with ID {JobId} already exists in the database.", job.Id);
                throw new InvalidOperationException($"A job with ID {job.Id} already exists.");
            }

            await _context.TranscriptionJobs.AddAsync(job);

            _logger.LogInformation("Successfully added transcription job with ID: {JobId}", job.Id);
        }
        catch (ArgumentNullException)
        {
            throw;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while adding transcription job with ID: {JobId}", job.Id);
            throw new InvalidOperationException($"Failed to add transcription job with ID {job.Id}. See inner exception for details.", ex);
        }
    }

    /// <summary>
    /// Retrieves a transcription job by its unique identifier.
    /// Validates: Requirement 7.3 - Query job status
    /// </summary>
    /// <param name="jobId">The unique identifier of the job.</param>
    /// <returns>The transcription job, or null if not found.</returns>
    /// <exception cref="InvalidOperationException">Thrown when a database error occurs.</exception>
    public async Task<TranscriptionJob?> GetByIdAsync(Guid jobId)
    {
        try
        {
            _logger.LogDebug("Retrieving transcription job with ID: {JobId}", jobId);

            var job = await _context.TranscriptionJobs
                .AsNoTracking()
                .FirstOrDefaultAsync(j => j.Id == jobId);

            if (job == null)
            {
                _logger.LogDebug("Transcription job with ID {JobId} not found.", jobId);
            }
            else
            {
                _logger.LogDebug("Successfully retrieved transcription job with ID: {JobId}, Status: {Status}", 
                    jobId, job.Status);
            }

            return job;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving transcription job with ID: {JobId}", jobId);
            throw new InvalidOperationException($"Failed to retrieve transcription job with ID {jobId}. See inner exception for details.", ex);
        }
    }

    /// <summary>
    /// Updates an existing transcription job in the repository.
    /// Validates: Requirement 7.2 - Update job status during processing
    /// </summary>
    /// <param name="job">The transcription job with updated values.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when job is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the job doesn't exist or a database error occurs.</exception>
    public async Task UpdateAsync(TranscriptionJob job)
    {
        if (job == null)
        {
            throw new ArgumentNullException(nameof(job), "Job cannot be null.");
        }

        try
        {
            _logger.LogInformation("Updating transcription job with ID: {JobId}, Status: {Status}", 
                job.Id, job.Status);

            // Check if job exists
            var existingJob = await _context.TranscriptionJobs
                .AsNoTracking()
                .FirstOrDefaultAsync(j => j.Id == job.Id);

            if (existingJob == null)
            {
                _logger.LogError("Cannot update job with ID {JobId} - job not found in database.", job.Id);
                throw new InvalidOperationException($"Cannot update job with ID {job.Id} - job not found.");
            }

            // Detach any existing tracked instance with the same key to avoid the EF Core
            // identity conflict that occurs when the DbContext is shared across multiple
            // service calls within the same pipeline execution (e.g. Hangfire background job).
            var trackedEntry = _context.ChangeTracker.Entries<TranscriptionJob>()
                .FirstOrDefault(e => e.Entity.Id == job.Id);
            if (trackedEntry != null)
            {
                trackedEntry.State = EntityState.Detached;
            }

            _context.TranscriptionJobs.Update(job);

            _logger.LogInformation("Successfully updated transcription job with ID: {JobId}", job.Id);
        }
        catch (ArgumentNullException)
        {
            throw;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating transcription job with ID: {JobId}", job.Id);
            throw new InvalidOperationException($"Failed to update transcription job with ID {job.Id}. See inner exception for details.", ex);
        }
    }

    /// <summary>
    /// Deletes a transcription job from the repository.
    /// Validates: Requirement 7.5 - Clean up expired jobs
    /// </summary>
    /// <param name="job">The transcription job to delete.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when job is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when a database error occurs.</exception>
    public async Task DeleteAsync(TranscriptionJob job)
    {
        if (job == null)
        {
            throw new ArgumentNullException(nameof(job), "Job cannot be null.");
        }

        try
        {
            _logger.LogInformation("Deleting transcription job with ID: {JobId}", job.Id);

            // Check if job exists
            var existingJob = await _context.TranscriptionJobs
                .AsNoTracking()
                .FirstOrDefaultAsync(j => j.Id == job.Id);

            if (existingJob == null)
            {
                _logger.LogWarning("Job with ID {JobId} not found in database - may have already been deleted.", job.Id);
                return; // Idempotent delete - don't throw if already deleted
            }

            // Detach any existing tracked instance with the same key before removing,
            // for the same reason as UpdateAsync — shared DbContext across pipeline calls.
            var trackedEntry = _context.ChangeTracker.Entries<TranscriptionJob>()
                .FirstOrDefault(e => e.Entity.Id == job.Id);
            if (trackedEntry != null)
            {
                trackedEntry.State = EntityState.Detached;
            }

            _context.TranscriptionJobs.Remove(job);

            _logger.LogInformation("Successfully deleted transcription job with ID: {JobId}", job.Id);
        }
        catch (ArgumentNullException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting transcription job with ID: {JobId}", job.Id);
            throw new InvalidOperationException($"Failed to delete transcription job with ID {job.Id}. See inner exception for details.", ex);
        }
    }

    /// <summary>
    /// Retrieves all transcription jobs that have expired and should be cleaned up.
    /// Validates: Requirement 7.5 - Calculate and display estimated completion time
    /// </summary>
    /// <param name="olderThan">The cutoff date/time. Jobs with ExpiresAt before this time are considered expired.</param>
    /// <returns>A list of expired transcription jobs.</returns>
    /// <exception cref="InvalidOperationException">Thrown when a database error occurs.</exception>
    public async Task<List<TranscriptionJob>> GetExpiredJobsAsync(DateTime olderThan)
    {
        try
        {
            _logger.LogInformation("Retrieving expired jobs older than: {OlderThan}", olderThan);

            var expiredJobs = await _context.TranscriptionJobs
                .AsNoTracking()
                .Where(j => j.ExpiresAt.HasValue && j.ExpiresAt.Value < olderThan)
                .OrderBy(j => j.ExpiresAt)
                .ToListAsync();

            _logger.LogInformation("Found {Count} expired jobs older than {OlderThan}", 
                expiredJobs.Count, olderThan);

            return expiredJobs;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving expired jobs older than: {OlderThan}", olderThan);
            throw new InvalidOperationException($"Failed to retrieve expired jobs. See inner exception for details.", ex);
        }
    }

    /// <summary>
    /// Saves all pending changes to the underlying data store.
    /// Validates: Requirement 7.4 - Include error message and failure stage for failed jobs
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="InvalidOperationException">Thrown when a database error occurs during save.</exception>
    public async Task SaveChangesAsync()
    {
        try
        {
            _logger.LogDebug("Saving changes to database");

            var entriesModified = await _context.SaveChangesAsync();

            _logger.LogDebug("Successfully saved {Count} changes to database", entriesModified);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogError(ex, "Concurrency error occurred while saving changes to database");
            throw new InvalidOperationException("A concurrency conflict occurred while saving changes. The record may have been modified by another process.", ex);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database update error occurred while saving changes");
            throw new InvalidOperationException("Failed to save changes to the database. See inner exception for details.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while saving changes to database");
            throw new InvalidOperationException("An unexpected error occurred while saving changes. See inner exception for details.", ex);
        }
    }
}
