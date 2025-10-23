using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using Shared.Logging.Middleware;

namespace Shared.Logging.Extensions;

public static class LoggingExtensions
{
    public static IServiceCollection AddStructuredLogging(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        // Configure Serilog
        Log.Logger = CreateLogger(configuration, environment);

        // Add correlation ID middleware
        services.AddScoped<CorrelationIdMiddleware>();
        
        return services;
    }

    public static ILogger CreateLogger(IConfiguration configuration, IHostEnvironment environment)
    {
        var loggerConfig = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithEnvironmentName()
            .Enrich.WithMachineName()
            .Enrich.WithProcessId()
            .Enrich.WithThreadId()
            .Enrich.WithProperty("Application", environment.ApplicationName)
            .Enrich.WithProperty("Environment", environment.EnvironmentName);

        // Console logging with structured format
        if (environment.IsDevelopment())
        {
            loggerConfig.WriteTo.Console(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}");
        }
        else
        {
            loggerConfig.WriteTo.Console(new CompactJsonFormatter());
        }

        // File logging with structured format
        var logPath = configuration["Logging:FilePath"] ?? "logs/app-.log";
        loggerConfig.WriteTo.File(
            new CompactJsonFormatter(),
            logPath,
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 30,
            fileSizeLimitBytes: 100 * 1024 * 1024); // 100MB

        // Override log level from configuration
        var logLevel = configuration["Logging:LogLevel:Default"];
        if (Enum.TryParse<LogEventLevel>(logLevel, out var level))
        {
            loggerConfig.MinimumLevel.Is(level);
        }

        return loggerConfig.CreateLogger();
    }
}