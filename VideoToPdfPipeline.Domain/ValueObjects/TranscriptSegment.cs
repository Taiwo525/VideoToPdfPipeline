namespace VideoToPdfPipeline.Domain.ValueObjects;

/// <summary>
/// Represents a single timestamped segment of transcribed text.
/// This is a value object that encapsulates a portion of transcribed speech
/// with its temporal boundaries and confidence score.
/// </summary>
public sealed class TranscriptSegment : IEquatable<TranscriptSegment>
{
    /// <summary>
    /// Gets the start time of this segment in the audio/video.
    /// </summary>
    public TimeSpan StartTime { get; }

    /// <summary>
    /// Gets the end time of this segment in the audio/video.
    /// </summary>
    public TimeSpan EndTime { get; }

    /// <summary>
    /// Gets the transcribed text content for this segment.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Gets the confidence score for this transcription segment (0.0 to 1.0).
    /// </summary>
    public float Confidence { get; }

    /// <summary>
    /// Gets the duration of this segment.
    /// </summary>
    public TimeSpan Duration => EndTime - StartTime;

    /// <summary>
    /// Initializes a new instance of the <see cref="TranscriptSegment"/> class.
    /// </summary>
    /// <param name="startTime">The start time of the segment.</param>
    /// <param name="endTime">The end time of the segment.</param>
    /// <param name="text">The transcribed text content.</param>
    /// <param name="confidence">The confidence score (0.0 to 1.0).</param>
    /// <exception cref="ArgumentException">Thrown when validation fails.</exception>
    public TranscriptSegment(TimeSpan startTime, TimeSpan endTime, string text, float confidence)
    {
        // Validate time range
        if (startTime < TimeSpan.Zero)
        {
            throw new ArgumentException("Start time cannot be negative.", nameof(startTime));
        }

        if (endTime < TimeSpan.Zero)
        {
            throw new ArgumentException("End time cannot be negative.", nameof(endTime));
        }

        if (endTime < startTime)
        {
            throw new ArgumentException(
                $"End time ({endTime}) must be greater than or equal to start time ({startTime}).",
                nameof(endTime));
        }

        // Validate text
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Text cannot be null or whitespace.", nameof(text));
        }

        // Validate confidence
        if (confidence < 0.0f || confidence > 1.0f)
        {
            throw new ArgumentException(
                $"Confidence must be between 0.0 and 1.0, but was {confidence}.",
                nameof(confidence));
        }

        StartTime = startTime;
        EndTime = endTime;
        Text = text.Trim();
        Confidence = confidence;
    }

    /// <summary>
    /// Determines whether this segment overlaps with another segment.
    /// </summary>
    /// <param name="other">The other segment to check for overlap.</param>
    /// <returns>True if the segments overlap; otherwise, false.</returns>
    public bool OverlapsWith(TranscriptSegment other)
    {
        if (other == null)
        {
            throw new ArgumentNullException(nameof(other));
        }

        return StartTime < other.EndTime && EndTime > other.StartTime;
    }

    /// <summary>
    /// Determines whether the specified time falls within this segment.
    /// </summary>
    /// <param name="time">The time to check.</param>
    /// <returns>True if the time is within this segment; otherwise, false.</returns>
    public bool Contains(TimeSpan time)
    {
        return time >= StartTime && time <= EndTime;
    }

    #region Equality

    public bool Equals(TranscriptSegment? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return StartTime.Equals(other.StartTime)
            && EndTime.Equals(other.EndTime)
            && Text.Equals(other.Text, StringComparison.Ordinal)
            && Confidence.Equals(other.Confidence);
    }

    public override bool Equals(object? obj)
    {
        return obj is TranscriptSegment other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(StartTime, EndTime, Text, Confidence);
    }

    public static bool operator ==(TranscriptSegment? left, TranscriptSegment? right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(TranscriptSegment? left, TranscriptSegment? right)
    {
        return !Equals(left, right);
    }

    #endregion

    /// <summary>
    /// Returns a string representation of this segment.
    /// </summary>
    public override string ToString()
    {
        return $"[{StartTime:hh\\:mm\\:ss\\.fff} - {EndTime:hh\\:mm\\:ss\\.fff}] {Text} (Confidence: {Confidence:P0})";
    }
}
