using Microsoft.EntityFrameworkCore;
using InventoryService.Data;

namespace InventoryService.Extensions;

public static class DatabaseExtensions
{
    public static async Task<IServiceProvider> EnsureDatabaseAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        const int maxRetries = 10;
        const int delaySeconds = 5;

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                logger.LogInformation("Attempt {Attempt}/{MaxRetries}: Checking database connection and applying migrations...", attempt, maxRetries);
                
                // Test database connection
                await context.Database.CanConnectAsync();
                
                // Apply any pending migrations
                await context.Database.MigrateAsync();
                
                logger.LogInformation("Database migrations applied successfully.");

                // Seed the database with initial data
                await DatabaseSeeder.SeedAsync(context, logger);
                
                logger.LogInformation("Database initialization completed successfully.");
                break;
            }
            catch (Exception ex) when (attempt < maxRetries)
            {
                logger.LogWarning(ex, "Attempt {Attempt}/{MaxRetries} failed. Retrying in {DelaySeconds} seconds...", attempt, maxRetries, delaySeconds);
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to initialize database after {MaxRetries} attempts.", maxRetries);
                throw;
            }
        }

        return serviceProvider;
    }

    public static async Task<bool> CheckDatabaseHealthAsync(this IServiceProvider serviceProvider)
    {
        try
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            
            // Simple health check - try to connect and query
            await context.Database.CanConnectAsync();
            
            // Verify we can query the database
            await context.Products.CountAsync();
            
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static IServiceCollection AddDatabaseHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddDbContextCheck<InventoryDbContext>("inventory-database", tags: new[] { "database", "inventory" });

        return services;
    }
}