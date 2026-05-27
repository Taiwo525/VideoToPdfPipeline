namespace VideoToPdfPipeline.Domain.Enums;

/// <summary>
/// Represents the desired download quality / mode for a video or audio file.
/// AudioOnly is the recommended setting for the transcription pipeline because
/// it skips full-video transfer, reducing download size by ~95 %.
/// </summary>
public enum DownloadQuality
{
    /// <summary>
    /// Download audio stream only — no video data transferred.
    /// Ideal for the transcription → PDF pipeline.
    /// </summary>
    AudioOnly = 0,

    /// <summary>
    /// Lowest available video quality (e.g. 144p / 240p).
    /// </summary>
    Low = 1,

    /// <summary>
    /// Medium video quality (e.g. 480p).
    /// </summary>
    Medium = 2,

    /// <summary>
    /// High video quality (e.g. 720p).
    /// </summary>
    High = 3,

    /// <summary>
    /// Best available quality — largest file size.
    /// </summary>
    Best = 4
}
