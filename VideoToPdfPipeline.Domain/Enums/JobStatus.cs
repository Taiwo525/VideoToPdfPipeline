namespace VideoToPdfPipeline.Domain.Enums;

/// <summary>
/// Represents the current status of a transcription job in the processing pipeline.
/// Validates: Requirements 1.5, 7.1
/// </summary>
public enum JobStatus
{
    /// <summary>
    /// Job has been created and is waiting to start processing.
    /// </summary>
    Pending,

    /// <summary>
    /// Job is currently downloading the video from the source platform.
    /// </summary>
    Downloading,

    /// <summary>
    /// Job is extracting audio from the downloaded video file.
    /// </summary>
    Extracting,

    /// <summary>
    /// Job is transcribing the extracted audio to text using Whisper.
    /// </summary>
    Transcribing,

    /// <summary>
    /// Job is structuring the raw transcript using local LLM.
    /// </summary>
    Structuring,

    /// <summary>
    /// Job is generating the final PDF document.
    /// </summary>
    Generating,

    /// <summary>
    /// Job has completed successfully and the PDF is ready for download.
    /// </summary>
    Completed,

    /// <summary>
    /// Job has failed at some stage of processing. Check ErrorMessage for details.
    /// </summary>
    Failed,

    /// <summary>
    /// Job has been cancelled by the user or system.
    /// </summary>
    Cancelled
}
