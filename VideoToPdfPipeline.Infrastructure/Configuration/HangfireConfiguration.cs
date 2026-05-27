using Hangfire;
using Hangfire.Dashboard;
using Hangfire.Storage.SQLite;
using Microsoft.Extensions.DependencyInjection;

namespace VideoToPdfPipeline.Infrastructure.Configuration;

/// <summary>
/// Configuration for Hangfire background job processing
/// </summary>
public static class HangfireConfiguration
{
    /// <summary>
    /// Adds Hangfire services with SQLite storage to the service collection
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="connectionString">SQLite connection string for Hangfire storage</param>
    /// <param name="workerCount">Number of concurrent background workers (default: 5)</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddHangfireServices(
        this IServiceCollection services,
        string connectionString,
        int workerCount = 5)
    {
        // Add Hangfire services with SQLite storage
        services.AddHangfire(configuration => configuration
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSQLiteStorage(connectionString, new SQLiteStorageOptions
            {
                // Queue poll interval
                QueuePollInterval = TimeSpan.FromSeconds(15),

                // Job expiration check interval
                JobExpirationCheckInterval = TimeSpan.FromHours(1),

                // Counter aggregation interval
                CountersAggregateInterval = TimeSpan.FromMinutes(5),

                // Distributed lock timeout
                DistributedLockLifetime = TimeSpan.FromMinutes(1)
            }));

        // Add Hangfire server with configured worker count
        services.AddHangfireServer(options =>
        {
            // Number of concurrent workers
            options.WorkerCount = workerCount;
            
            // Server name for identification
            options.ServerName = $"VideoTranscription-{Environment.MachineName}";
            
            // Queues to process (default queue)
            options.Queues = new[] { "default" };
            
            // Shutdown timeout
            options.ShutdownTimeout = TimeSpan.FromMinutes(5);
            
            // Schedule polling interval
            options.SchedulePollingInterval = TimeSpan.FromSeconds(15);
            
            // Heartbeat interval
            options.HeartbeatInterval = TimeSpan.FromSeconds(30);
            
            // Server timeout
            options.ServerTimeout = TimeSpan.FromMinutes(5);
            
            // Server check interval
            options.ServerCheckInterval = TimeSpan.FromMinutes(5);
        });

        return services;
    }

    /// <summary>
    /// Configures global Hangfire job filters and settings
    /// </summary>
    public static void ConfigureGlobalJobFilters()
    {
        // Configure automatic retry with exponential backoff
        GlobalJobFilters.Filters.Add(new AutomaticRetryAttribute
        {
            // Number of retry attempts (0 means no automatic retry - we handle retries manually in pipeline)
            Attempts = 0,

            // Delay between retries (not used since Attempts = 0)
            DelaysInSeconds = new[] { 60, 300, 900 } // 1 min, 5 min, 15 min
        });
    }

    /// <summary>
    /// Gets the recommended Hangfire dashboard options
    /// </summary>
    /// <returns>Dashboard options configured for production use</returns>
    public static DashboardOptions GetDashboardOptions()
    {
        return new DashboardOptions
        {
            // Dashboard title
            AppPath = "/",

            // Display name
            DashboardTitle = "Video Transcription Jobs",

            // Stats polling interval
            StatsPollingInterval = 5000, // 5 seconds

            // Authorization filters (add custom authorization in production)
            Authorization = new IDashboardAuthorizationFilter[] { new HangfireDashboardAuthorizationFilter() },

            // Display storage connection string
            DisplayStorageConnectionString = false,

            // Enable dark mode
            DarkModeEnabled = true,

            // Ignore antiforgery token (for API-only scenarios)
            IgnoreAntiforgeryToken = false
        };
    }
}

/// <summary>
/// Basic authorization filter for Hangfire dashboard
/// WARNING: This allows all requests. In production, implement proper authorization.
/// </summary>
public class HangfireDashboardAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        // TODO: Implement proper authorization in production
        // For now, allow all requests (suitable for local development only)
        // In production, check user roles, authentication, etc.
        return true;
    }
}
