namespace VideoToPdfPipeline.Domain.Enums;

/// <summary>
/// Represents the available Whisper model sizes for speech transcription.
/// Each size offers different trade-offs between speed, accuracy, and resource usage.
/// </summary>
public enum WhisperModelSize
{
    /// <summary>
    /// Tiny model (~75 MB) - Fastest processing, least accurate
    /// </summary>
    Tiny,

    /// <summary>
    /// Base model (~150 MB) - Good balance between speed and accuracy (default)
    /// </summary>
    Base,

    /// <summary>
    /// Small model (~500 MB) - Better accuracy, moderate speed
    /// </summary>
    Small,

    /// <summary>
    /// Medium model (~1.5 GB) - High accuracy, slower processing
    /// </summary>
    Medium,

    /// <summary>
    /// Large model (~3 GB) - Best accuracy, slowest processing
    /// </summary>
    Large
}
