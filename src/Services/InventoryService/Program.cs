using Microsoft.EntityFrameworkCore;
using InventoryService.Data;
using InventoryService.Extensions;
using Shared.Messaging.Extensions;
using Shared.Logging.Extensions;
using Shared.Logging.Middleware;
using Shared.ExceptionHandling.Extensions;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
builder.Services.AddStructuredLogging(builder.Configuration, builder.Environment);
builder.Host.UseSerilog();

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure Entity Framework
builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configure JWT Authentication
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.Authority = builder.Configuration["JWT:Issuer"];
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["JWT:Issuer"],
            ValidAudience = builder.Configuration["JWT:Audience"],
            IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                System.Text.Encoding.UTF8.GetBytes(builder.Configuration["JWT:SecretKey"]!))
        };
    });

// Register application services
builder.Services.AddScoped<InventoryService.Repositories.IProductRepository, InventoryService.Repositories.ProductRepository>();
builder.Services.AddScoped<InventoryService.Services.IProductService, InventoryService.Services.ProductService>();

// Register RabbitMQ messaging services
builder.Services.AddRabbitMQMessaging(builder.Configuration);
builder.Services.AddMessageConsumer<Shared.Messaging.Contracts.StockReductionEvent>();
builder.Services.AddMessageHandler<Shared.Messaging.Contracts.StockReductionEvent, InventoryService.MessageHandlers.StockReductionHandler>();

// Register background service for message consumption
builder.Services.AddHostedService<InventoryService.Services.MessageConsumerService>();

// Add global exception handling
builder.Services.AddGlobalExceptionHandling();

// Add health checks
builder.Services.AddDatabaseHealthChecks();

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