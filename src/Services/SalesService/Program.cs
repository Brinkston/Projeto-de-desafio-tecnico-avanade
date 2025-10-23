using Microsoft.EntityFrameworkCore;
using SalesService.Data;
using SalesService.Extensions;
using SalesService.Services;
using SalesService.Repositories;
using SalesService.Configuration;
using Shared.Authentication.Extensions;
using Shared.Messaging.Extensions;
using Shared.Logging.Extensions;
using Shared.Logging.Middleware;
using Shared.ExceptionHandling.Extensions;
using Polly;
using Polly.Extensions.Http;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
builder.Services.AddStructuredLogging(builder.Configuration, builder.Environment);
builder.Host.UseSerilog();

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add Entity Framework
builder.Services.AddDbContext<SalesDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add JWT Authentication
builder.Services.AddJwtAuthentication(builder.Configuration);

// Configure Inventory Service settings
var inventorySettings = new InventoryServiceSettings();
builder.Configuration.GetSection(InventoryServiceSettings.SectionName).Bind(inventorySettings);
builder.Services.AddSingleton(inventorySettings);

// Add HTTP Client for Inventory Service with Polly policies
builder.Services.AddHttpClient<IInventoryService, InventoryService>(client =>
{
    client.BaseAddress = new Uri(inventorySettings.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(inventorySettings.TimeoutSeconds);
})
.AddPolicyHandler(GetRetryPolicy(inventorySettings))
.AddPolicyHandler(GetCircuitBreakerPolicy(inventorySettings));

// Add RabbitMQ messaging
builder.Services.AddRabbitMQMessaging(builder.Configuration);

// Register application services
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderService, OrderService>();

// Add global exception handling
builder.Services.AddGlobalExceptionHandling();

// Add health checks
builder.Services.AddDatabaseHealthChecks();

static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(InventoryServiceSettings settings)
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(
            retryCount: settings.RetryCount,
            sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
}

static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy(InventoryServiceSettings settings)
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .CircuitBreakerAsync(
            handledEventsAllowedBeforeBreaking: settings.CircuitBreakerFailureThreshold,
            durationOfBreak: TimeSpan.FromSeconds(settings.CircuitBreakerDurationSeconds),
            onBreak: (result, duration) =>
            {
                Log.Warning("Circuit breaker opened for {Duration}ms due to {Exception}", duration.TotalMilliseconds, result.Exception?.Message ?? "Unknown error");
            },
            onReset: () =>
            {
                Log.Information("Circuit breaker closed - service is healthy again");
            });
}

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Add correlation ID middleware
app.UseMiddleware<CorrelationIdMiddleware>();

// Add global exception handling
app.UseMiddleware<Shared.ExceptionHandling.Middleware.GlobalExceptionMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Map health check endpoints
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false
});

// Initialize database with retry logic
await app.Services.EnsureDatabaseAsync();

app.Run();

// Make Program class accessible for testing
public partial class Program { }