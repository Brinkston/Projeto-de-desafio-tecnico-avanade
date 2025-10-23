using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using ApiGateway.Extensions;
using Shared.Logging.Extensions;
using Shared.Logging.Middleware;
using Shared.ExceptionHandling.Extensions;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
builder.Services.AddStructuredLogging(builder.Configuration, builder.Environment);
builder.Host.UseSerilog();

// Add configuration
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);
builder.Configuration.AddJsonFile($"ocelot.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);

// Add services
builder.Services.AddOcelot();

// Add JWT Authentication
builder.Services.AddJwtAuthentication(builder.Configuration);

// Add CORS
builder.Services.AddGatewayCors(builder.Environment);

// Add global exception handling
builder.Services.AddGlobalExceptionHandling();

// Add health checks
builder.Services.AddHealthChecks();



var app = builder.Build();

// Configure middleware pipeline in correct order
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<Shared.ExceptionHandling.Middleware.GlobalExceptionMiddleware>();

// Add request/response logging (only in development)
if (app.Environment.IsDevelopment())
{
    app.UseMiddleware<ApiGateway.Middleware.RequestResponseLoggingMiddleware>();
    app.UseCors("DevelopmentCors");
}
else
{
    app.UseCors("ProductionCors");
}

// Security headers
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    
    await next();
});

// Add health check endpoint
app.MapHealthChecks("/health");

// Add authentication before Ocelot
app.UseAuthentication();

// Use Ocelot
await app.UseOcelot();

app.Run();

// Make Program class accessible for testing
public partial class Program { }