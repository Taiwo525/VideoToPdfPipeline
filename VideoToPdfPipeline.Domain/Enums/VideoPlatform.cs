namespace VideoToPdfPipeline.Domain.Enums;

/// <summary>
/// Represents the video hosting platform from which a video is sourced.
/// Validates: Requirements 9.1, 9.2, 9.3, 9.4
/// </summary>
public enum VideoPlatform
{
    /// <summary>
    /// YouTube video platform (youtube.com or youtu.be).
    /// </summary>
    YouTube,

    /// <summary>
    /// Instagram video platform (instagram.com).
    /// </summary>
    Instagram,

    /// <summary>
    /// Facebook video platform (facebook.com or fb.watch).
    /// </summary>
    Facebook,

    /// <summary>
    /// Vimeo video platform (vimeo.com).
    /// </summary>
    Vimeo,

    /// <summary>
    /// Dailymotion video platform (dailymotion.com).
    /// </summary>
    Dailymotion,

    /// <summary>
    /// Direct URL to a video file (.mp4, .avi, .mov, .mkv, .webm).
    /// </summary>
    DirectUrl,

    /// <summary>
    /// Unknown or unsupported platform.
    /// </summary>
    Unknown
}
