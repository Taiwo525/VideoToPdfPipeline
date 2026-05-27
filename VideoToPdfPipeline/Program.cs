using FFMpegCore;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Microsoft.Extensions.Options;
using OllamaSharp;
using VideoToPdfPipeline.Application.Interfaces;
using VideoToPdfPipeline.Application.Jobs;
using VideoToPdfPipeline.Application.Services;
using VideoToPdfPipeline.Configuration;
using VideoToPdfPipeline.Domain.ValueObjects;
using VideoToPdfPipeline.Domain.Interfaces;
using VideoToPdfPipeline.Infrastructure.Configuration;
using VideoToPdfPipeline.Infrastructure.Data;
using VideoToPdfPipeline.Infrastructure.Repositories;
using VideoToPdfPipeline.Infrastructure.Services;
using VideoToPdfPipeline.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();

builder.Host.UseSerilog();

// Add configuration settings
builder.Services.Configure<StorageSettings>(builder.Configuration.GetSection("VideoTranscription:Storage"));
builder.Services.Configure<WhisperSettings>(builder.Configuration.GetSection("VideoTranscription:Whisper"));
builder.Services.Configure<OllamaSettings>(builder.Configuration.GetSection("VideoTranscription:Ollama"));
builder.Services.Configure<JobSettings>(builder.Configuration.GetSection("VideoTranscription:Jobs"));
builder.Services.Configure<DownloadSettings>(builder.Configuration.GetSection("VideoTranscription:Download"));

// Add DbContext
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<TranscriptionDbContext>(options =>
    options.UseSqlite(connectionString));

// Register Ollama API client
builder.Services.AddScoped<IOllamaApiClient>(provider =>
{
    var settings = provider.GetRequiredService<IOptions<OllamaSettings>>();
    var ollamaUri = new Uri(settings.Value.BaseUrl);
    return new OllamaApiClient(ollamaUri);
});

// Register repositories
builder.Services.AddScoped<IJobRepository, JobRepository>();

// Register domain services
builder.Services.AddScoped<IValidationService, ValidationService>();
builder.Services.AddScoped<YoutubeDownloadService>();
builder.Services.AddScoped<MultiPlatformDownloadService>();
builder.Services.AddScoped<IDownloadService, CompositeDownloadService>();
builder.Services.AddScoped<IAudioExtractionService, AudioExtractionService>();

// Register WhisperTranscriptionService as Singleton (model loaded once per app lifetime)
builder.Services.AddHttpClient<WhisperTranscriptionService>();
builder.Services.AddSingleton<ITranscriptionService>(provider =>
{
    var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
    var httpClient = httpClientFactory.CreateClient(nameof(WhisperTranscriptionService));
    var logger = provider.GetRequiredService<ILogger<WhisperTranscriptionService>>();
    var settings = provider.GetRequiredService<IOptions<WhisperSettings>>();
    return new WhisperTranscriptionService(logger, httpClient, settings);
});

// Register OllamaTextStructuringService with config from appsettings
builder.Services.AddScoped<ITextStructuringService>(provider =>
{
    var ollama = provider.GetRequiredService<IOllamaApiClient>();
    var logger = provider.GetRequiredService<ILogger<OllamaTextStructuringService>>();
    var settings = provider.GetRequiredService<IOptions<OllamaSettings>>();
    var maxChunk = builder.Configuration.GetValue<int>("VideoTranscription:Ollama:MaxChunkCharacters", 12000);
    return new OllamaTextStructuringService(
        ollama,
        logger,
        settings.Value.ModelName,
        settings.Value.Timeout,
        maxChunk);
});

builder.Services.AddScoped<IPdfGenerationService, PdfGenerationService>();
builder.Services.AddScoped<ICleanupService, CleanupService>();

// Register application services
builder.Services.AddScoped<IJobService, JobService>();
builder.Services.AddScoped<TranscriptionPipelineJob>();

// Add Hangfire
var hangfireConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var workerCount = builder.Configuration.GetValue<int>("Hangfire:WorkerCount", 3);
builder.Services.AddHangfireServices(hangfireConnectionString!, workerCount);

// Configure global Hangfire filters
HangfireConfiguration.ConfigureGlobalJobFilters();

// Add controllers
builder.Services.AddControllers();

// Add OpenAPI
builder.Services.AddOpenApi();

// Add CORS if needed
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Create storage directories on startup
try
{
    var storageSettings = builder.Configuration.GetSection("VideoTranscription:Storage").Get<StorageSettings>();
    if (storageSettings != null)
    {
        Directory.CreateDirectory(storageSettings.VideoPath);
        Directory.CreateDirectory(storageSettings.AudioPath);
        Directory.CreateDirectory(storageSettings.TranscriptPath);
        Directory.CreateDirectory(storageSettings.PdfPath);
        
        var whisperSettings = builder.Configuration.GetSection("VideoTranscription:Whisper").Get<WhisperSettings>();
        if (whisperSettings != null)
        {
            Directory.CreateDirectory(whisperSettings.ModelPath);
        }
        
        Log.Information("Storage directories created successfully");
    }
}
catch (Exception ex)
{
    Log.Error(ex, "Failed to create storage directories");
}

// Configure FFMpegCore binary path
try
{
    var ffmpegPath = builder.Configuration.GetValue<string>("FFmpegBinaryFolder");
    if (!string.IsNullOrWhiteSpace(ffmpegPath))
    {
        GlobalFFOptions.Configure(opts => opts.BinaryFolder = ffmpegPath);
        Log.Information("FFmpeg configured with binary folder: {FfmpegPath}", ffmpegPath);
    }
    else
    {
        Log.Warning("FFmpegBinaryFolder not set in configuration — FFmpeg must be available on PATH");
    }
}
catch (Exception ex)
{
    Log.Error(ex, "Failed to configure FFmpeg binary path");
}

// Apply database migrations
try
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<TranscriptionDbContext>();
    dbContext.Database.Migrate();
    Log.Information("Database migrations applied successfully");
}
catch (Exception ex)
{
    Log.Error(ex, "Failed to apply database migrations");
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Use global exception handler
app.UseGlobalExceptionHandler();

// Use Serilog request logging
app.UseSerilogRequestLogging();

// Use CORS
app.UseCors();

app.UseHttpsRedirection();

app.UseAuthorization();

app.UseHangfireServer();

// Configure Hangfire dashboard
app.UseHangfireDashboard("/hangfire", HangfireConfiguration.GetDashboardOptions());

app.MapControllers();

// Register recurring jobs
RecurringJob.AddOrUpdate<ICleanupService>(
    "cleanup-expired-jobs",
    service => service.CleanupExpiredJobsAsync(),
    "0 */6 * * *"); // Every 6 hours

try
{
    Log.Information("Starting Video Transcription Application");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
