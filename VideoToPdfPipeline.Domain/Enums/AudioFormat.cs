namespace VideoToPdfPipeline.Domain.Enums;

/// <summary>
/// Represents the audio format used for extracted audio files.
/// Validates: Requirements 3.2
/// </summary>
public enum AudioFormat
{
    /// <summary>
    /// Waveform Audio File Format - Uncompressed PCM audio.
    /// Preferred format for Whisper transcription (16kHz, mono).
    /// </summary>
    Wav,

    /// <summary>
    /// MPEG Audio Layer III - Compressed audio format.
    /// </summary>
    Mp3,

    /// <summary>
    /// MPEG-4 Audio - Compressed audio format commonly used in MP4 containers.
    /// </summary>
    M4a,

    /// <summary>
    /// Free Lossless Audio Codec - Compressed but lossless audio format.
    /// </summary>
    Flac
}
