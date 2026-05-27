# Video Transcription Application

A production-ready .NET 10 application that processes videos from YouTube URLs or direct file uploads (video/audio), extracts audio, transcribes speech using local Whisper models, structures text with Ollama LLM, and generates professional PDF documents. All processing occurs locally with zero cloud costs.

## Features

- **YouTube Support**: Download and transcribe videos from YouTube URLs
- **Instagram Support**: Download and transcribe videos from Instagram posts, reels, and IGTV
- **Facebook Support**: Download and transcribe videos from Facebook watch and posts
- **File Upload Support**: Upload video or audio files directly for transcription
- **Local Processing**: All operations run locally - no cloud dependencies or costs
- **Speech Transcription**: Uses OpenAI's Whisper models for accurate speech-to-text
- **Text Structuring**: Leverages local Ollama LLM to organize and format transcripts
- **PDF Generation**: Creates professional PDF documents with metadata and timestamps
- **Background Processing**: Hangfire-based job queue for concurrent processing
- **Clean Architecture**: Domain-driven design with clear separation of concerns
- **Comprehensive Logging**: Serilog integration with file and console outputs
- **Automatic Cleanup**: Scheduled cleanup of expired jobs and temporary files

## Technologies & Tools Used

### Core Framework
- **.NET 10** - Latest .NET framework for building modern, high-performance applications
- **ASP.NET Core** - Web framework for building RESTful APIs
- **C# 12** - Programming language with modern features

### Architecture & Design Patterns
- **Clean Architecture** - Separation of concerns with Domain, Application, Infrastructure, and API layers
- **Domain-Driven Design (DDD)** - Business logic encapsulation in domain entities and value objects
- **Repository Pattern** - Data access abstraction layer
- **Dependency Injection** - Built-in .NET DI container for loose coupling

### Database & ORM
- **Entity Framework Core 9.0** - Object-relational mapper for database operations
- **SQLite** - Lightweight, file-based database for job storage and tracking
- **Microsoft.EntityFrameworkCore.Sqlite** - EF Core provider for SQLite

### Video Processing
- **YoutubeExplode 6.4.4** - Library for downloading videos from YouTube without API keys
- **yt-dlp** (External, Optional) - Universal video downloader for Instagram, Facebook, and other platforms
- **FFMpegCore 5.4.0** - .NET wrapper for FFmpeg to extract audio from video files
- **FFmpeg** (External) - Multimedia framework for audio/video processing

### Speech Recognition
- **Whisper.net 1.7.4** - .NET bindings for OpenAI's Whisper speech recognition model
- **Whisper.net.Runtime 1.7.4** - Runtime components for Whisper model execution
- **OpenAI Whisper Models** - State-of-the-art speech-to-text models (Tiny, Base, Small, Medium, Large)

### AI & Text Processing
- **Ollama** (External) - Local LLM runtime for running language models
- **OllamaSharp 3.0.8** - .NET client library for interacting with Ollama API
- **Phi3:mini / Llama3:8b** - Language models for structuring and formatting transcripts

### PDF Generation
- **PdfSharp 6.2.0** - Library for creating and manipulating PDF documents
- **Markdown Parsing** - Custom implementation for formatting structured text in PDFs

### Background Job Processing
- **Hangfire.Core 1.8.23** - Background job processing framework
- **Hangfire.AspNetCore 1.8.23** - ASP.NET Core integration for Hangfire
- **Hangfire.Storage.SQLite 0.4.3** - SQLite storage provider for Hangfire jobs

### Logging
- **Serilog.AspNetCore 8.0.3** - Structured logging framework
- **Serilog.Sinks.File 6.0.0** - File output sink for Serilog
- **Serilog.Sinks.Console** - Console output sink for Serilog

### Configuration & Validation
- **Microsoft.Extensions.Options** - Options pattern for configuration management
- **System.ComponentModel.DataAnnotations** - Validation attributes for configuration and DTOs

### API Documentation
- **OpenAPI (Swagger)** - API documentation and testing interface
- **Microsoft.AspNetCore.OpenApi** - OpenAPI specification generation

### Security
- **Custom Security Validators** - URL validation, file size limits, path traversal prevention
- **CORS Support** - Cross-origin resource sharing configuration

### Development Tools
- **PowerShell Scripts** - Setup and prerequisite checking scripts
- **Git** - Version control system

## Tool Purposes Summary

| Tool/Technology | Purpose |
|----------------|---------|
| **.NET 10 & ASP.NET Core** | Core application framework and web API hosting |
| **Entity Framework Core + SQLite** | Database operations and job persistence |
| **YoutubeExplode** | Download videos from YouTube without API keys |
| **FFmpeg + FFMpegCore** | Extract audio from video files (16kHz, mono, WAV) |
| **Whisper.net** | Speech-to-text transcription with high accuracy |
| **Ollama + OllamaSharp** | Local LLM for structuring and formatting transcripts |
| **PdfSharp** | Generate professional PDF documents with metadata |
| **Hangfire** | Background job queue and scheduling system |
| **Serilog** | Structured logging with file and console outputs |
| **OpenAPI/Swagger** | API documentation and interactive testing |

## Prerequisites

Before running the application, ensure you have the following installed:

### Required

1. **.NET 10 SDK**
   - Download from: https://dotnet.microsoft.com/download/dotnet/10.0
   - Verify installation: `dotnet --version`

2. **FFmpeg**
   - Download from: https://ffmpeg.org/download.html
   - Add to system PATH
   - Verify installation: `ffmpeg -version`

3. **Ollama**
   - Download from: https://ollama.ai/download
   - Install and start the Ollama service
   - Pull required model: `ollama pull phi3:mini` (or `ollama pull llama3:8b`)
   - Verify installation: `ollama list`

### Optional

- **yt-dlp** (For Instagram, Facebook, and other platforms)
  - Install via pip: `pip install yt-dlp`
  - Or download from: https://github.com/yt-dlp/yt-dlp/releases
  - Add to system PATH
  - Verify installation: `yt-dlp --version`

### Database Management Tools (Optional but Recommended)

To view and manage the SQLite database, you can use any of these tools:

1. **DB Browser for SQLite** (Recommended - Free & Easy)
   - Download from: https://sqlitebrowser.org/
   - Visual interface for browsing tables, running queries, and editing data
   - Available for Windows, macOS, and Linux

2. **Visual Studio Code Extensions**
   - **SQLite Viewer** by Florian Klampfer
   - **SQLite** by alexcvzz
   - Install from VS Code Extensions marketplace

3. **Command Line**
   - SQLite CLI: `sqlite3 transcription.db`
   - Comes pre-installed on macOS and Linux
   - Windows: Download from https://www.sqlite.org/download.html

4. **Azure Data Studio** (Microsoft)
   - Download from: https://docs.microsoft.com/en-us/sql/azure-data-studio/download
   - Install SQLite extension
   - Professional database management interface

## Installation

### 1. Clone the Repository

```bash
git clone <repository-url>
cd VideoToPdfPipeline
```

### 2. Restore Dependencies

```bash
dotnet restore
```

### 3. Configure Application Settings

Edit `VideoToPdfPipeline/appsettings.json` to customize settings:

```json
{
  "VideoTranscription": {
    "Storage": {
      "BasePath": "./storage",
      "MaxStorageSizeGB": 50
    },
    "Whisper": {
      "ModelPath": "./models/whisper",
      "DefaultModelSize": "Base",
      "UseGpu": false
    },
    "Ollama": {
      "BaseUrl": "http://localhost:11434",
      "ModelName": "phi3:mini",
      "Timeout": 120
    },
    "Jobs": {
      "MaxConcurrentJobs": 3,
      "JobRetentionDays": 7,
      "CleanupIntervalHours": 6
    }
  }
}
```

### 4. Initialize Database

```bash
cd VideoToPdfPipeline
dotnet ef database update
```

### 5. Download Whisper Models

The application will automatically download Whisper models on first use. To pre-download:

```bash
# Models will be downloaded to ./models/whisper/ on first transcription
# Or manually download from: https://huggingface.co/ggerganov/whisper.cpp
```

### 6. Access the Database (Optional)

To view and manage your transcription jobs:

**Quick Method:**
```powershell
# Run the database opener script
.\open-database.ps1
```

**Manual Method:**
- Download DB Browser for SQLite from https://sqlitebrowser.org/
- Open `VideoToPdfPipeline/transcription.db`
- See [DATABASE_GUIDE.md](DATABASE_GUIDE.md) for detailed instructions

## Running the Application

### Development Mode

```bash
cd VideoToPdfPipeline
dotnet run
```

The application will start on:
- HTTP: `http://localhost:5000`
- HTTPS: `https://localhost:5001`
- Hangfire Dashboard: `http://localhost:5000/hangfire`

### Production Mode

```bash
dotnet publish -c Release -o ./publish
cd publish
dotnet VideoToPdfPipeline.dll
```

## API Endpoints

### 1. Create Transcription Job from YouTube URL

**POST** `/api/transcription/youtube`

Creates a new transcription job for a YouTube video URL.

**Request Body:**
```json
{
  "videoUrl": "https://www.youtube.com/watch?v=VIDEO_ID",
  "options": {
    "preferredLanguage": "en",
    "includeTimestamps": true,
    "modelSize": "Base"
  }
}
```

**Response:**
```json
{
  "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "videoUrl": "https://www.youtube.com/watch?v=VIDEO_ID",
  "status": "Pending",
  "progress": 0,
  "createdAt": "2024-01-01T00:00:00Z"
}
```

### 2. Upload Video File for Transcription

**POST** `/api/transcription/upload/video`

Uploads a video file and creates a transcription job.

**Request:** `multipart/form-data`
- `file` (required): Video file (mp4, avi, mov, mkv, webm, flv, wmv, m4v)
- `preferredLanguage` (optional): Language code (e.g., "en", "es", "fr")
- `includeTimestamps` (optional): Boolean, default true
- `modelSize` (optional): Whisper model size (Tiny, Base, Small, Medium, Large), default "Base"

**File Size Limit:** 5 GB

**Example using cURL:**
```bash
curl -X POST "http://localhost:5000/api/transcription/upload/video" \
  -F "file=@/path/to/video.mp4" \
  -F "preferredLanguage=en" \
  -F "includeTimestamps=true" \
  -F "modelSize=Base"
```

**Response:**
```json
{
  "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "Pending",
  "progress": 0,
  "createdAt": "2024-01-01T00:00:00Z"
}
```

### 3. Upload Audio File for Transcription

**POST** `/api/transcription/upload/audio`

Uploads an audio file and creates a transcription job (skips video download and audio extraction).

**Request:** `multipart/form-data`
- `file` (required): Audio file (wav, mp3, m4a, flac, ogg, aac)
- `preferredLanguage` (optional): Language code (e.g., "en", "es", "fr")
- `includeTimestamps` (optional): Boolean, default true
- `modelSize` (optional): Whisper model size (Tiny, Base, Small, Medium, Large), default "Base"

**File Size Limit:** 2 GB

**Example using cURL:**
```bash
curl -X POST "http://localhost:5000/api/transcription/upload/audio" \
  -F "file=@/path/to/audio.mp3" \
  -F "preferredLanguage=en" \
  -F "includeTimestamps=true" \
  -F "modelSize=Base"
```

**Response:**
```json
{
  "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "Pending",
  "progress": 0,
  "createdAt": "2024-01-01T00:00:00Z"
}
```

### 4. Get Job Status

**GET** `/api/transcription/{jobId}`

Retrieves the current status and details of a transcription job.

**Response:**
```json
{
  "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "videoUrl": "https://www.youtube.com/watch?v=VIDEO_ID",
  "status": "Completed",
  "progress": 100,
  "createdAt": "2024-01-01T00:00:00Z",
  "completedAt": "2024-01-01T00:05:00Z",
  "pdfPath": "./storage/pdfs/3fa85f64-5717-4562-b3fc-2c963f66afa6.pdf"
}
```

**Job Statuses:**
- `Pending`: Job created, waiting to start
- `Downloading`: Downloading video (YouTube only)
- `Extracting`: Extracting audio from video
- `Transcribing`: Transcribing audio to text
- `Structuring`: Structuring transcript with LLM
- `Generating`: Generating PDF document
- `Completed`: Job finished successfully
- `Failed`: Job failed (check error message)
- `Cancelled`: Job was cancelled

### 5. Download PDF

**GET** `/api/transcription/{jobId}/download`

Downloads the generated PDF for a completed job.

**Response:** PDF file stream

### 6. Cancel Job

**DELETE** `/api/transcription/{jobId}`

Cancels a pending or in-progress job.

**Response:** 204 No Content

### 7. Legacy Endpoint (Backward Compatibility)

**POST** `/api/transcription`

Creates a transcription job from YouTube URL (redirects to `/api/transcription/youtube`).

Same request/response format as endpoint #1.

## Configuration Options

### Storage Settings

- `BasePath`: Base directory for all storage operations
- `VideoPath`: Directory for downloaded videos
- `AudioPath`: Directory for extracted audio files
- `TranscriptPath`: Directory for transcript files
- `PdfPath`: Directory for generated PDFs
- `MaxStorageSizeGB`: Maximum storage size limit

### Whisper Settings

- `ModelPath`: Directory for Whisper model files
- `DefaultModelSize`: Default model size (Tiny, Base, Small, Medium, Large)
- `UseGpu`: Enable GPU acceleration (requires CUDA)

### Ollama Settings

- `BaseUrl`: Ollama API endpoint
- `ModelName`: LLM model to use (phi3:mini, llama3:8b, etc.)
- `Timeout`: Request timeout in seconds

### Job Settings

- `MaxConcurrentJobs`: Maximum concurrent transcription jobs
- `JobRetentionDays`: Days to retain completed jobs
- `CleanupIntervalHours`: Hours between cleanup operations

### Download Settings

- `MaxRetries`: Maximum retry attempts for failed downloads
- `TimeoutSeconds`: Download timeout in seconds
- `UserAgent`: HTTP user agent string

## Monitoring

### Hangfire Dashboard

Access the Hangfire dashboard at `http://localhost:5000/hangfire` to monitor:
- Active jobs
- Scheduled jobs
- Failed jobs
- Job history
- Server statistics

### Logs

Logs are written to:
- Console (development)
- `logs/app-YYYYMMDD.log` (rolling daily files, 30-day retention)

Log levels:
- Information: General application flow
- Warning: Unexpected but handled situations
- Error: Errors and exceptions
- Fatal: Critical failures

## Troubleshooting

### FFmpeg Not Found

**Error:** `FFmpeg executable not found`

**Solution:**
1. Install FFmpeg from https://ffmpeg.org/download.html
2. Add FFmpeg to system PATH
3. Restart the application

### Ollama Connection Failed

**Error:** `The text structuring service (Ollama) is not available`

**Solution:**
1. Ensure Ollama is installed and running
2. Check Ollama is accessible at `http://localhost:11434`
3. Pull required model: `ollama pull phi3:mini`
4. Verify with: `ollama list`

### Whisper Model Download Failed

**Error:** `The transcription model could not be loaded`

**Solution:**
1. Check internet connection
2. Ensure sufficient disk space in `./models/whisper/`
3. Manually download models from https://huggingface.co/ggerganov/whisper.cpp
4. Place models in the configured `ModelPath`

### Video Download Failed

**Error:** `Failed to download the video`

**Solution:**
1. Verify the YouTube URL is correct and accessible
2. Check if the video is private or restricted
3. Check network connectivity
4. Ensure YoutubeExplode package is up to date

**Note:** Multi-platform support (Vimeo, Dailymotion) has been removed. Only YouTube URLs are supported.

### Database Migration Failed

**Error:** `Failed to apply database migrations`

**Solution:**
1. Delete `transcription.db` file
2. Run `dotnet ef database update` again
3. Check file permissions in the application directory

### Insufficient Disk Space

**Error:** `Insufficient disk space`

**Solution:**
1. Free up disk space
2. Adjust `MaxStorageSizeGB` in configuration
3. Reduce `JobRetentionDays` for more frequent cleanup
4. Manually delete old files from storage directories

## Architecture

The application follows Clean Architecture principles:

```
VideoToPdfPipeline/
├── VideoToPdfPipeline.Domain/          # Core business logic and entities
│   ├── Entities/                       # Domain entities
│   ├── Enums/                          # Domain enumerations
│   ├── Interfaces/                     # Service interfaces
│   └── ValueObjects/                   # Value objects
├── VideoToPdfPipeline.Application/     # Application services and DTOs
│   ├── DTOs/                           # Data transfer objects
│   ├── Interfaces/                     # Application interfaces
│   ├── Jobs/                           # Background jobs
│   └── Services/                       # Application services
├── VideoToPdfPipeline.Infrastructure/  # External concerns
│   ├── Configuration/                  # Infrastructure configuration
│   ├── Data/                           # Database context and migrations
│   ├── Repositories/                   # Data access implementations
│   └── Services/                       # Service implementations
└── VideoToPdfPipeline/                 # API layer
    ├── Configuration/                  # Configuration classes
    ├── Controllers/                    # API controllers
    ├── Middleware/                     # Custom middleware
    ├── Security/                       # Security utilities
    └── Utilities/                      # Helper utilities
```

## Performance Considerations

### Model Selection

- **Tiny** (~75 MB): Fastest, least accurate - good for quick testing
- **Base** (~150 MB): Balanced speed and accuracy - recommended default
- **Small** (~500 MB): Better accuracy, moderate speed
- **Medium** (~1.5 GB): High accuracy, slower processing
- **Large** (~3 GB): Best accuracy, slowest processing

### Concurrent Jobs

Adjust `MaxConcurrentJobs` based on system resources:
- 1-2 jobs: Low-end systems (4GB RAM, 2 cores)
- 3-5 jobs: Mid-range systems (8GB RAM, 4 cores)
- 5-10 jobs: High-end systems (16GB+ RAM, 8+ cores)

### GPU Acceleration

Enable `UseGpu: true` if you have a CUDA-compatible GPU:
- Requires NVIDIA GPU with CUDA support
- Significantly faster transcription (3-5x speedup)
- Requires Whisper.net.Runtime.Cuda package

## Security

- URL validation prevents access to localhost and private IPs
- Path traversal protection for file access
- File size limits prevent resource exhaustion
- Automatic cleanup of temporary files
- CORS configuration for API access control

## License

[Your License Here]

## Support

For issues, questions, or contributions, please [open an issue](repository-issues-url) on GitHub.


## Supported File Formats

### Video Files (Upload)
- MP4 (.mp4)
- AVI (.avi)
- MOV (.mov)
- MKV (.mkv)
- WebM (.webm)
- FLV (.flv)
- WMV (.wmv)
- M4V (.m4v)

**Maximum Size:** 5 GB

### Audio Files (Upload)
- WAV (.wav) - Recommended for best quality
- MP3 (.mp3)
- M4A (.m4a)
- FLAC (.flac)
- OGG (.ogg)
- AAC (.aac)

**Maximum Size:** 2 GB

### YouTube Videos
- Standard YouTube URLs: `https://www.youtube.com/watch?v=VIDEO_ID`
- Short YouTube URLs: `https://youtu.be/VIDEO_ID`

**Note:** Video must be publicly accessible (not private or region-restricted)

## Usage Examples

### Example 1: Transcribe YouTube Video
```bash
curl -X POST "http://localhost:5000/api/transcription/youtube" \
  -H "Content-Type: application/json" \
  -d '{
    "videoUrl": "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
    "options": {
      "preferredLanguage": "en",
      "includeTimestamps": true,
      "modelSize": "Base"
    }
  }'
```

### Example 2: Upload and Transcribe Video File
```bash
curl -X POST "http://localhost:5000/api/transcription/upload/video" \
  -F "file=@/path/to/meeting-recording.mp4" \
  -F "preferredLanguage=en" \
  -F "includeTimestamps=true" \
  -F "modelSize=Small"
```

### Example 3: Upload and Transcribe Audio File
```bash
curl -X POST "http://localhost:5000/api/transcription/upload/audio" \
  -F "file=@/path/to/podcast-episode.mp3" \
  -F "preferredLanguage=en" \
  -F "includeTimestamps=false" \
  -F "modelSize=Base"
```

### Example 4: Check Job Status
```bash
curl -X GET "http://localhost:5000/api/transcription/3fa85f64-5717-4562-b3fc-2c963f66afa6"
```

### Example 5: Download Generated PDF
```bash
curl -X GET "http://localhost:5000/api/transcription/3fa85f64-5717-4562-b3fc-2c963f66afa6/download" \
  -o transcription.pdf
```


## Database Management

### Locating the Database File

The SQLite database file is created in the application's root directory:
- **File Name:** `transcription.db`
- **Location:** `VideoToPdfPipeline/VideoToPdfPipeline/transcription.db`

You may also see these companion files (automatically managed by SQLite):
- `transcription.db-shm` - Shared memory file
- `transcription.db-wal` - Write-Ahead Log file

### Opening the Database

#### Option 1: DB Browser for SQLite (Easiest)

1. Download and install DB Browser for SQLite from https://sqlitebrowser.org/
2. Launch the application
3. Click **"Open Database"**
4. Navigate to `VideoToPdfPipeline/VideoToPdfPipeline/transcription.db`
5. Select the file and click **"Open"**

You can now:
- Browse tables (TranscriptionJobs, HangfireJobs, etc.)
- View data in a spreadsheet-like interface
- Run SQL queries in the "Execute SQL" tab
- Export data to CSV or other formats

#### Option 2: Visual Studio Code

1. Install the **SQLite Viewer** extension by Florian Klampfer
2. In VS Code, right-click on `transcription.db` file
3. Select **"Open Database"**
4. The database will open in a new tab showing all tables

#### Option 3: Command Line (SQLite CLI)

```bash
# Navigate to the project directory
cd VideoToPdfPipeline/VideoToPdfPipeline

# Open the database
sqlite3 transcription.db

# Common commands:
.tables                          # List all tables
.schema TranscriptionJobs        # Show table structure
SELECT * FROM TranscriptionJobs; # View all jobs
.quit                            # Exit
```

### Useful SQL Queries

#### View All Transcription Jobs
```sql
SELECT 
    Id, 
    VideoUrl, 
    Status, 
    Progress, 
    CreatedAt, 
    CompletedAt 
FROM TranscriptionJobs 
ORDER BY CreatedAt DESC;
```

#### View Jobs by Status
```sql
SELECT * FROM TranscriptionJobs 
WHERE Status = 'Completed';
```

#### View Failed Jobs with Errors
```sql
SELECT 
    Id, 
    VideoUrl, 
    ErrorMessage, 
    FailureStage, 
    CreatedAt 
FROM TranscriptionJobs 
WHERE Status = 'Failed' 
ORDER BY CreatedAt DESC;
```

#### Count Jobs by Status
```sql
SELECT 
    Status, 
    COUNT(*) as Count 
FROM TranscriptionJobs 
GROUP BY Status;
```

#### View Recent Jobs (Last 24 hours)
```sql
SELECT * FROM TranscriptionJobs 
WHERE CreatedAt >= datetime('now', '-1 day') 
ORDER BY CreatedAt DESC;
```

#### Delete Old Completed Jobs
```sql
DELETE FROM TranscriptionJobs 
WHERE Status = 'Completed' 
AND CompletedAt < datetime('now', '-30 days');
```

### Database Schema

The main table structure:

**TranscriptionJobs Table:**
- `Id` (TEXT, Primary Key) - Job GUID
- `VideoUrl` (TEXT) - Source video URL (if applicable)
- `VideoPath` (TEXT) - Path to video file
- `AudioPath` (TEXT) - Path to extracted audio
- `TranscriptPath` (TEXT) - Path to transcript file
- `PdfPath` (TEXT) - Path to generated PDF
- `Platform` (INTEGER) - Video platform enum
- `Status` (INTEGER) - Job status enum
- `Progress` (INTEGER) - Progress percentage (0-100)
- `Metadata` (TEXT) - JSON serialized video metadata
- `Options` (TEXT) - JSON serialized transcription options
- `ErrorMessage` (TEXT) - Error details if failed
- `FailureStage` (TEXT) - Stage where failure occurred
- `CreatedAt` (TEXT) - Job creation timestamp
- `StartedAt` (TEXT) - Processing start timestamp
- `CompletedAt` (TEXT) - Completion timestamp
- `ExpiresAt` (TEXT) - Expiration timestamp

### Backup and Restore

#### Backup Database
```bash
# Simple copy
cp transcription.db transcription_backup_$(date +%Y%m%d).db

# Or using SQLite
sqlite3 transcription.db ".backup transcription_backup.db"
```

#### Restore Database
```bash
# Stop the application first
# Then replace the database file
cp transcription_backup.db transcription.db

# Or using SQLite
sqlite3 transcription.db ".restore transcription_backup.db"
```

### Troubleshooting Database Issues

#### Database is Locked
If you get a "database is locked" error:
1. Close all applications accessing the database
2. Stop the application
3. Delete the `-shm` and `-wal` files
4. Restart the application

#### Database is Corrupted
```bash
# Check database integrity
sqlite3 transcription.db "PRAGMA integrity_check;"

# If corrupted, try to recover
sqlite3 transcription.db ".recover" | sqlite3 recovered.db
```

#### Reset Database
To start fresh:
```bash
# Stop the application
# Delete the database files
rm transcription.db transcription.db-shm transcription.db-wal

# Restart the application - it will create a new database
dotnet run
```
