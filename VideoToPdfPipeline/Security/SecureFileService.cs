namespace VideoToPdfPipeline.Security;

/// <summary>
/// Secure file service for safe file access with path traversal prevention
/// </summary>
public class SecureFileService
{
    private readonly string _allowedDirectory;
    private readonly ILogger<SecureFileService> _logger;

    public SecureFileService(string allowedDirectory, ILogger<SecureFileService> logger)
    {
        _allowedDirectory = Path.GetFullPath(allowedDirectory);
        _logger = logger;
    }

    /// <summary>
    /// Gets a PDF file stream with access control and path traversal prevention
    /// </summary>
    /// <param name="filePath">The file path to access</param>
    /// <returns>File stream if access is allowed</returns>
    /// <exception cref="UnauthorizedAccessException">Thrown when access is denied</exception>
    /// <exception cref="FileNotFoundException">Thrown when file is not found</exception>
    public async Task<Stream> GetPdfStreamAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            _logger.LogWarning("Attempted to access file with null or empty path");
            throw new ArgumentException("File path cannot be null or empty", nameof(filePath));
        }

        // Resolve to absolute path
        var fullPath = Path.GetFullPath(filePath);

        // Check if path is within allowed directory (prevent path traversal)
        if (!IsPathWithinAllowedDirectory(fullPath))
        {
            _logger.LogWarning("Path traversal attempt detected: {FilePath}", filePath);
            throw new UnauthorizedAccessException("Access to the requested file is denied");
        }

        // Check if file exists
        if (!File.Exists(fullPath))
        {
            _logger.LogWarning("File not found: {FilePath}", fullPath);
            throw new FileNotFoundException("The requested file was not found", fullPath);
        }

        // Check if file is a PDF
        if (!fullPath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Attempted to access non-PDF file: {FilePath}", fullPath);
            throw new UnauthorizedAccessException("Only PDF files can be accessed");
        }

        try
        {
            _logger.LogInformation("Serving file: {FilePath}", fullPath);
            return new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to open file: {FilePath}", fullPath);
            throw;
        }
    }

    /// <summary>
    /// Checks if a path is within the allowed directory (prevents path traversal attacks)
    /// </summary>
    /// <param name="path">The path to check</param>
    /// <returns>True if path is within allowed directory, false otherwise</returns>
    public bool IsPathWithinAllowedDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        try
        {
            var fullPath = Path.GetFullPath(path);
            var allowedPath = Path.GetFullPath(_allowedDirectory);

            // Ensure the path starts with the allowed directory
            return fullPath.StartsWith(allowedPath, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to validate path: {Path}", path);
            return false;
        }
    }

    /// <summary>
    /// Validates a request token (optional feature for additional security)
    /// </summary>
    /// <param name="token">The token to validate</param>
    /// <param name="jobId">The job ID associated with the token</param>
    /// <returns>True if token is valid, false otherwise</returns>
    public bool ValidateRequestToken(string? token, Guid jobId)
    {
        // TODO: Implement token validation logic if needed
        // For now, this is a placeholder for future implementation
        // Could use JWT tokens, HMAC signatures, or other token mechanisms

        if (string.IsNullOrWhiteSpace(token))
        {
            // If no token is provided, allow access (tokens are optional)
            return true;
        }

        // Implement token validation logic here
        _logger.LogWarning("Token validation not implemented. Token: {Token}, JobId: {JobId}", token, jobId);
        return true;
    }
}
