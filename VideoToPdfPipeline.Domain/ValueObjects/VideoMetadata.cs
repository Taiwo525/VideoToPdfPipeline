namespace VideoToPdfPipeline.Domain.ValueObjects;

/// <summary>
/// Value object representing metadata information about a video.
/// Validates: Requirements 2.6, 5.2, 5.3
/// </summary>
public sealed class VideoMetadata : IEquatable<VideoMetadata>
{
    /// <summary>
    /// Gets the title of the video.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// Gets the duration of the video.
    /// </summary>
    public TimeSpan Duration { get; }

    /// <summary>
    /// Gets the author/creator of the video.
    /// </summary>
    public string? Author { get; }

    /// <summary>
    /// Gets the upload date of the video.
    /// </summary>
    public DateTime? UploadDate { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="VideoMetadata"/> class.
    /// </summary>
    /// <param name="title">The title of the video. Required.</param>
    /// <param name="duration">The duration of the video. Required.</param>
    /// <param name="author">The author/creator of the video. Optional.</param>
    /// <param name="uploadDate">The upload date of the video. Optional.</param>
    /// <exception cref="ArgumentException">Thrown when title is null, empty, or whitespace.</exception>
    /// <exception cref="ArgumentException">Thrown when duration is negative.</exception>
    public VideoMetadata(
        string title,
        TimeSpan duration,
        string? author = null,
        DateTime? uploadDate = null)
    {
        // Validate title (required field)
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException(
                "Video title cannot be null, empty, or whitespace.",
                nameof(title));
        }

        // Validate duration (must be non-negative)
        if (duration < TimeSpan.Zero)
        {
            throw new ArgumentException(
                "Video duration cannot be negative.",
                nameof(duration));
        }

        // Validate upload date (cannot be in the future)
        if (uploadDate.HasValue && uploadDate.Value > DateTime.UtcNow)
        {
            throw new ArgumentException(
                "Video upload date cannot be in the future.",
                nameof(uploadDate));
        }

        Title = title.Trim();
        Duration = duration;
        Author = string.IsNullOrWhiteSpace(author) ? null : author.Trim();
        UploadDate = uploadDate;
    }

    /// <summary>
    /// Creates a minimal instance of <see cref="VideoMetadata"/> with only required fields.
    /// </summary>
    /// <param name="title">The title of the video.</param>
    /// <param name="duration">The duration of the video.</param>
    /// <returns>A new instance with only title and duration.</returns>
    public static VideoMetadata Create(string title, TimeSpan duration)
    {
        return new VideoMetadata(title, duration);
    }

    /// <summary>
    /// Creates a complete instance of <see cref="VideoMetadata"/> with all fields.
    /// </summary>
    /// <param name="title">The title of the video.</param>
    /// <param name="duration">The duration of the video.</param>
    /// <param name="author">The author/creator of the video.</param>
    /// <param name="uploadDate">The upload date of the video.</param>
    /// <returns>A new instance with all metadata fields.</returns>
    public static VideoMetadata CreateComplete(
        string title,
        TimeSpan duration,
        string author,
        DateTime uploadDate)
    {
        return new VideoMetadata(title, duration, author, uploadDate);
    }

    #region Equality

    public bool Equals(VideoMetadata? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return Title == other.Title
            && Duration == other.Duration
            && Author == other.Author
            && UploadDate == other.UploadDate;
    }

    public override bool Equals(object? obj)
    {
        return obj is VideoMetadata other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Title, Duration, Author, UploadDate);
    }

    public static bool operator ==(VideoMetadata? left, VideoMetadata? right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(VideoMetadata? left, VideoMetadata? right)
    {
        return !Equals(left, right);
    }

    #endregion

    /// <summary>
    /// Returns a string representation of the video metadata.
    /// </summary>
    public override string ToString()
    {
        var author = Author ?? "Unknown";
        var uploadDate = UploadDate?.ToString("yyyy-MM-dd") ?? "Unknown";
        return $"Title: {Title}, Duration: {Duration:hh\\:mm\\:ss}, Author: {author}, Upload Date: {uploadDate}";
    }
}
