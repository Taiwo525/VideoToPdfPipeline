namespace VideoToPdfPipeline.Application.DTOs;

/// <summary>
/// Describes a single downloadable stream available for a given URL.
/// Returned by the GET /api/download/streams endpoint.
/// </summary>
public sealed class AvailableStreamInfo
{
    /// <summary>Platform-specific format/stream identifier (e.g. yt-dlp format id).</summary>
    public string FormatId { get; init; } = string.Empty;

    /// <summary>File container extension (e.g. "mp4", "webm", "m4a").</summary>
    public string Extension { get; init; } = string.Empty;

    /// <summary>Approximate file size in bytes, if known.</summary>
    public long? FileSizeBytes { get; init; }

    /// <summary>Human-readable quality label (e.g. "720p", "Audio 128kbps").</summary>
    public string QualityLabel { get; init; } = string.Empty;

    /// <summary>True when the stream contains no video — audio only.</summary>
    public bool IsAudioOnly { get; init; }

    /// <summary>Audio bitrate in kbps, if available.</summary>
    public int? AudioBitrateKbps { get; init; }

    /// <summary>Video resolution string (e.g. "1280x720"), null for audio-only streams.</summary>
    public string? Resolution { get; init; }
}
