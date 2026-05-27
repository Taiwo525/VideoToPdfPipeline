# Video Transcription Application - Prerequisites Check Script

Write-Host "==================================" -ForegroundColor Cyan
Write-Host "Prerequisites Check" -ForegroundColor Cyan
Write-Host "==================================" -ForegroundColor Cyan
Write-Host ""

$allPrerequisitesMet = $true

# Check .NET 10 SDK
Write-Host "Checking .NET 10 SDK..." -NoNewline
try {
    $dotnetVersion = dotnet --version 2>$null
    if ($dotnetVersion -match "^10\.") {
        Write-Host " OK ($dotnetVersion)" -ForegroundColor Green
    } else {
        Write-Host " FAILED" -ForegroundColor Red
        Write-Host "  Found version: $dotnetVersion" -ForegroundColor Yellow
        Write-Host "  Required: .NET 10.x" -ForegroundColor Yellow
        Write-Host "  Download from: https://dotnet.microsoft.com/download/dotnet/10.0" -ForegroundColor Yellow
        $allPrerequisitesMet = $false
    }
} catch {
    Write-Host " NOT FOUND" -ForegroundColor Red
    Write-Host "  Download from: https://dotnet.microsoft.com/download/dotnet/10.0" -ForegroundColor Yellow
    $allPrerequisitesMet = $false
}

# Check FFmpeg
Write-Host "Checking FFmpeg..." -NoNewline
try {
    $ffmpegVersion = ffmpeg -version 2>$null | Select-Object -First 1
    if ($ffmpegVersion) {
        Write-Host " OK" -ForegroundColor Green
        Write-Host "  $ffmpegVersion" -ForegroundColor Gray
    } else {
        Write-Host " NOT FOUND" -ForegroundColor Red
        Write-Host "  Download from: https://ffmpeg.org/download.html" -ForegroundColor Yellow
        $allPrerequisitesMet = $false
    }
} catch {
    Write-Host " NOT FOUND" -ForegroundColor Red
    Write-Host "  Download from: https://ffmpeg.org/download.html" -ForegroundColor Yellow
    $allPrerequisitesMet = $false
}

# Check Ollama
Write-Host "Checking Ollama..." -NoNewline
try {
    $ollamaVersion = ollama --version 2>$null
    if ($ollamaVersion) {
        Write-Host " OK ($ollamaVersion)" -ForegroundColor Green
        
        # Check if Ollama is running
        Write-Host "Checking Ollama service..." -NoNewline
        try {
            $response = Invoke-WebRequest -Uri "http://localhost:11434/api/tags" -Method Get -TimeoutSec 2 -ErrorAction Stop
            Write-Host " RUNNING" -ForegroundColor Green
            
            # Check for required models
            $models = ($response.Content | ConvertFrom-Json).models
            $hasModel = $false
            foreach ($model in $models) {
                if ($model.name -match "phi3:mini" -or $model.name -match "llama3:8b") {
                    Write-Host "  Found model: $($model.name)" -ForegroundColor Gray
                    $hasModel = $true
                }
            }
            
            if (-not $hasModel) {
                Write-Host "  WARNING: No required models found" -ForegroundColor Yellow
                Write-Host "  Run: ollama pull phi3:mini" -ForegroundColor Yellow
            }
        } catch {
            Write-Host " NOT RUNNING" -ForegroundColor Red
            Write-Host "  Start Ollama service and run: ollama pull phi3:mini" -ForegroundColor Yellow
            $allPrerequisitesMet = $false
        }
    } else {
        Write-Host " NOT FOUND" -ForegroundColor Red
        Write-Host "  Download from: https://ollama.ai/download" -ForegroundColor Yellow
        $allPrerequisitesMet = $false
    }
} catch {
    Write-Host " NOT FOUND" -ForegroundColor Red
    Write-Host "  Download from: https://ollama.ai/download" -ForegroundColor Yellow
    $allPrerequisitesMet = $false
}

# Check yt-dlp (optional)
Write-Host "Checking yt-dlp (optional)..." -NoNewline
try {
    $ytdlpVersion = yt-dlp --version 2>$null
    if ($ytdlpVersion) {
        Write-Host " OK ($ytdlpVersion)" -ForegroundColor Green
    } else {
        Write-Host " NOT FOUND" -ForegroundColor Yellow
        Write-Host "  Optional for Vimeo, Dailymotion support" -ForegroundColor Gray
        Write-Host "  Install: pip install yt-dlp" -ForegroundColor Gray
    }
} catch {
    Write-Host " NOT FOUND" -ForegroundColor Yellow
    Write-Host "  Optional for Vimeo, Dailymotion support" -ForegroundColor Gray
    Write-Host "  Install: pip install yt-dlp" -ForegroundColor Gray
}

Write-Host ""
Write-Host "==================================" -ForegroundColor Cyan

if ($allPrerequisitesMet) {
    Write-Host "All required prerequisites are met!" -ForegroundColor Green
    Write-Host "You can now run: dotnet run" -ForegroundColor Green
} else {
    Write-Host "Some prerequisites are missing." -ForegroundColor Red
    Write-Host "Please install the missing components and run this script again." -ForegroundColor Red
}

Write-Host "==================================" -ForegroundColor Cyan
Write-Host ""
