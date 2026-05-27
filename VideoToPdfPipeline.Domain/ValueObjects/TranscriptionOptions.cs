using VideoToPdfPipeline.Domain.Enums;

namespace VideoToPdfPipeline.Domain.ValueObjects;

/// <summary>
/// Value object representing configuration options for the transcription process.
/// Validates: Requirements 4.2, 4.3, 5.5
/// </summary>
public sealed class TranscriptionOptions : IEquatable<TranscriptionOptions>
{
    /// <summary>
    /// Gets the preferred language for transcription (e.g., "en", "es", "fr").
    /// If null, the language will be auto-detected.
    /// </summary>
    public string? PreferredLanguage { get; }

    /// <summary>
    /// Gets a value indicating whether to include timestamps in the transcription output.
    /// Default is true.
    /// </summary>
    public bool IncludeTimestamps { get; }

    /// <summary>
    /// Gets the Whisper model size to use for transcription.
    /// Default is Base (good balance between speed and accuracy).
    /// </summary>
    public WhisperModelSize ModelSize { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="TranscriptionOptions"/> class.
    /// </summary>
    /// <param name="preferredLanguage">The preferred language code (e.g., "en", "es"). Optional.</param>
    /// <param name="includeTimestamps">Whether to include timestamps. Default is true.</param>
    /// <param name="modelSize">The Whisper model size to use. Default is Base.</param>
    /// <exception cref="ArgumentException">Thrown when preferredLanguage format is invalid.</exception>
    public TranscriptionOptions(
        string? preferredLanguage = null,
        bool includeTimestamps = true,
        WhisperModelSize modelSize = WhisperModelSize.Base)
    {
        // Validate language code if provided (should be 2-3 letter ISO code)
        if (!string.IsNullOrWhiteSpace(preferredLanguage))
        {
            var trimmedLanguage = preferredLanguage.Trim().ToLowerInvariant();
            if (trimmedLanguage.Length < 2 || trimmedLanguage.Length > 3)
            {
                throw new ArgumentException(
                    "Preferred language must be a 2-3 letter ISO language code (e.g., 'en', 'es', 'fr').",
                    nameof(preferredLanguage));
            }

            // Basic validation: only letters allowed
            if (!trimmedLanguage.All(char.IsLetter))
            {
                throw new ArgumentException(
                    "Preferred language code must contain only letters.",
                    nameof(preferredLanguage));
            }

            PreferredLanguage = trimmedLanguage;
        }
        else
        {
            PreferredLanguage = null;
        }

        IncludeTimestamps = includeTimestamps;
        ModelSize = modelSize;
    }

    /// <summary>
    /// Creates a default instance of <see cref="TranscriptionOptions"/> with standard settings.
    /// </summary>
    /// <returns>A new instance with default values (auto-detect language, include timestamps, Base model).</returns>
    public static TranscriptionOptions Default()
    {
        return new TranscriptionOptions();
    }

    /// <summary>
    /// Creates a new instance with a specific model size.
    /// </summary>
    /// <param name="modelSize">The Whisper model size to use.</param>
    /// <returns>A new instance with the specified model size.</returns>
    public static TranscriptionOptions WithModelSize(WhisperModelSize modelSize)
    {
        return new TranscriptionOptions(modelSize: modelSize);
    }

    /// <summary>
    /// Creates a new instance with a specific language.
    /// </summary>
    /// <param name="language">The preferred language code.</param>
    /// <returns>A new instance with the specified language.</returns>
    public static TranscriptionOptions WithLanguage(string language)
    {
        return new TranscriptionOptions(preferredLanguage: language);
    }

    #region Equality

    public bool Equals(TranscriptionOptions? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return PreferredLanguage == other.PreferredLanguage
            && IncludeTimestamps == other.IncludeTimestamps
            && ModelSize == other.ModelSize;
    }

    public override bool Equals(object? obj)
    {
        return obj is TranscriptionOptions other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(PreferredLanguage, IncludeTimestamps, ModelSize);
    }

    public static bool operator ==(TranscriptionOptions? left, TranscriptionOptions? right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(TranscriptionOptions? left, TranscriptionOptions? right)
    {
        return !Equals(left, right);
    }

    #endregion

    /// <summary>
    /// Returns a string representation of the transcription options.
    /// </summary>
    public override string ToString()
    {
        var language = PreferredLanguage ?? "auto-detect";
        var timestamps = IncludeTimestamps ? "with timestamps" : "without timestamps";
        return $"Language: {language}, Model: {ModelSize}, {timestamps}";
    }
}
