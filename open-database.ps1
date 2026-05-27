# Open SQLite Database Script
# This script helps you quickly open the transcription database

Write-Host "==================================" -ForegroundColor Cyan
Write-Host "SQLite Database Opener" -ForegroundColor Cyan
Write-Host "==================================" -ForegroundColor Cyan
Write-Host ""

$dbPath = Join-Path $PSScriptRoot "VideoToPdfPipeline\transcription.db"

# Check if database exists
if (-not (Test-Path $dbPath)) {
    Write-Host "Database not found at: $dbPath" -ForegroundColor Red
    Write-Host ""
    Write-Host "The database will be created when you run the application for the first time." -ForegroundColor Yellow
    Write-Host "Run: dotnet run" -ForegroundColor Yellow
    Write-Host ""
    pause
    exit
}

Write-Host "Database found: $dbPath" -ForegroundColor Green
Write-Host ""

# Get database file info
$dbInfo = Get-Item $dbPath
Write-Host "File Size: $([math]::Round($dbInfo.Length / 1KB, 2)) KB" -ForegroundColor Gray
Write-Host "Last Modified: $($dbInfo.LastWriteTime)" -ForegroundColor Gray
Write-Host ""

Write-Host "Choose how to open the database:" -ForegroundColor Cyan
Write-Host ""
Write-Host "1. DB Browser for SQLite (Recommended)" -ForegroundColor White
Write-Host "2. Visual Studio Code" -ForegroundColor White
Write-Host "3. SQLite Command Line" -ForegroundColor White
Write-Host "4. Show database location in Explorer" -ForegroundColor White
Write-Host "5. View database info" -ForegroundColor White
Write-Host "6. Exit" -ForegroundColor White
Write-Host ""

$choice = Read-Host "Enter your choice (1-6)"

switch ($choice) {
    "1" {
        Write-Host ""
        Write-Host "Looking for DB Browser for SQLite..." -ForegroundColor Yellow
        
        # Common installation paths
        $dbBrowserPaths = @(
            "${env:ProgramFiles}\DB Browser for SQLite\DB Browser for SQLite.exe",
            "${env:ProgramFiles(x86)}\DB Browser for SQLite\DB Browser for SQLite.exe",
            "$env:LOCALAPPDATA\Programs\DB Browser for SQLite\DB Browser for SQLite.exe"
        )
        
        $dbBrowserPath = $dbBrowserPaths | Where-Object { Test-Path $_ } | Select-Object -First 1
        
        if ($dbBrowserPath) {
            Write-Host "Opening database in DB Browser..." -ForegroundColor Green
            Start-Process $dbBrowserPath -ArgumentList "`"$dbPath`""
        } else {
            Write-Host "DB Browser for SQLite not found!" -ForegroundColor Red
            Write-Host ""
            Write-Host "Download it from: https://sqlitebrowser.org/" -ForegroundColor Yellow
            Write-Host "After installation, run this script again." -ForegroundColor Yellow
            Start-Process "https://sqlitebrowser.org/"
        }
    }
    
    "2" {
        Write-Host ""
        Write-Host "Opening in Visual Studio Code..." -ForegroundColor Yellow
        
        try {
            Start-Process "code" -ArgumentList "`"$dbPath`""
            Write-Host ""
            Write-Host "Database opened in VS Code!" -ForegroundColor Green
            Write-Host "Install 'SQLite Viewer' extension if you haven't already." -ForegroundColor Yellow
        } catch {
            Write-Host "Visual Studio Code not found!" -ForegroundColor Red
            Write-Host "Make sure VS Code is installed and added to PATH." -ForegroundColor Yellow
        }
    }
    
    "3" {
        Write-Host ""
        Write-Host "Opening SQLite command line..." -ForegroundColor Yellow
        Write-Host ""
        Write-Host "Useful commands:" -ForegroundColor Cyan
        Write-Host "  .tables                          - List all tables" -ForegroundColor Gray
        Write-Host "  .schema TranscriptionJobs        - Show table structure" -ForegroundColor Gray
        Write-Host "  SELECT * FROM TranscriptionJobs; - View all jobs" -ForegroundColor Gray
        Write-Host "  .quit                            - Exit" -ForegroundColor Gray
        Write-Host ""
        
        try {
            sqlite3 $dbPath
        } catch {
            Write-Host "SQLite command line tool not found!" -ForegroundColor Red
            Write-Host ""
            Write-Host "Download from: https://www.sqlite.org/download.html" -ForegroundColor Yellow
            Write-Host "Look for 'sqlite-tools' package for Windows." -ForegroundColor Yellow
        }
    }
    
    "4" {
        Write-Host ""
        Write-Host "Opening database location in Explorer..." -ForegroundColor Yellow
        Start-Process "explorer.exe" -ArgumentList "/select,`"$dbPath`""
    }
    
    "5" {
        Write-Host ""
        Write-Host "==================================" -ForegroundColor Cyan
        Write-Host "Database Information" -ForegroundColor Cyan
        Write-Host "==================================" -ForegroundColor Cyan
        Write-Host ""
        Write-Host "Location: $dbPath" -ForegroundColor White
        Write-Host "Size: $([math]::Round($dbInfo.Length / 1KB, 2)) KB" -ForegroundColor White
        Write-Host "Created: $($dbInfo.CreationTime)" -ForegroundColor White
        Write-Host "Modified: $($dbInfo.LastWriteTime)" -ForegroundColor White
        Write-Host ""
        
        # Try to get table count
        try {
            $tableCount = (sqlite3 $dbPath ".tables" 2>$null | Measure-Object -Line).Lines
            Write-Host "Tables: $tableCount" -ForegroundColor White
        } catch {
            Write-Host "Tables: Unable to count (SQLite CLI not installed)" -ForegroundColor Yellow
        }
        
        Write-Host ""
        Write-Host "Companion Files:" -ForegroundColor Cyan
        $companionFiles = Get-ChildItem (Split-Path $dbPath) -Filter "transcription.db*"
        foreach ($file in $companionFiles) {
            Write-Host "  - $($file.Name) ($([math]::Round($file.Length / 1KB, 2)) KB)" -ForegroundColor Gray
        }
        Write-Host ""
    }
    
    "6" {
        Write-Host ""
        Write-Host "Goodbye!" -ForegroundColor Green
        exit
    }
    
    default {
        Write-Host ""
        Write-Host "Invalid choice. Please run the script again." -ForegroundColor Red
    }
}

Write-Host ""
Write-Host "==================================" -ForegroundColor Cyan
pause
