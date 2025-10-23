using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using InventoryService.Data;
using SalesService.Data;
using AuthService.Data;
using Xunit;

namespace EndToEnd.Tests.Infrastructure;

/// <summary>
/// Custom WebApplicationFactory for end-to-end integration tests
/// </summary>
public class TestWebApplicationFactory : WebApplicationFactory<object>, IAsyncLifetime
{
    private readonly TestContainerSetup _containerSetup;
    private readonly string _serviceName;
    private readonly string _contentRoot;

    public TestWebApplicationFactory(TestContainerSetup containerSetup, string serviceName, string contentRoot)
    {
        _containerSetup = containerSetup;
        _serviceName = serviceName;
        _contentRoot = contentRoot;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseContentRoot(_contentRoot);
        
        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.Sources.Clear();
            
            // Add service-specific configuration files
            var appSettingsPath = Path.Combine(_contentRoot, "appsettings.json");
            if (File.Exists(appSettingsPath))
            {
                config.AddJsonFile(appSettingsPath, optional: true);
            }
            
            var testConfig = new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _containerSetup.SqlConnectionString,
                ["RabbitMQ:ConnectionString"] = _containerSetup.RabbitMqConnectionString,
                ["RabbitMQ:ExchangeName"] = "test.ecommerce.events",
                ["RabbitMQ:QueueName"] = $"test.{_serviceName.ToLower()}.queue",
                ["JWT:SecretKey"] = "test-secret-key-that-is-long-enough-for-hmac-sha256-algorithm-testing",
                ["JWT:Issuer"] = "test-ecommerce-platform",
                ["JWT:Audience"] = "test-ecommerce-clients",
                ["JWT:ExpirationMinutes"] = "60",
                ["JWT:ClockSkewMinutes"] = "5",
                ["InventoryService:BaseUrl"] = "http://localhost:5001",
                ["Logging:LogLevel:Default"] = "Warning",
                ["Logging:LogLevel:Microsoft"] = "Warning",
                ["Logging:LogLevel:Microsoft.Hosting.Lifetime"] = "Information"
            };

            if (_serviceName == "ApiGateway")
            {
                var testConfigPath = Path.Combine(Directory.GetCurrentDirectory(), "ocelot.Test.json");
                config.AddJsonFile(testConfigPath, optional: false, reloadOnChange: true);
            }

            config.AddInMemoryCollection(testConfig);
        });

        builder.ConfigureServices(services =>
        {
            // Configure logging for tests
            services.AddLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddConsole();
                logging.SetMinimumLevel(LogLevel.Warning);
            });

            // Replace database contexts with test database
            ReplaceDbContext<InventoryDbContext>(services);
            ReplaceDbContext<SalesDbContext>(services);
            ReplaceDbContext<AuthDbContext>(services);
        });

        // Configure the startup based on service type
        ConfigureServiceStartup(builder);
        
        builder.UseEnvironment("Test");
    }

    private void ConfigureServiceStartup(IWebHostBuilder builder)
    {
        switch (_serviceName)
        {
            case "AuthService":
                builder.UseStartup<AuthServiceTestStartup>();
                break;
            case "InventoryService":
                builder.UseStartup<InventoryServiceTestStartup>();
                break;
            case "SalesService":
                builder.UseStartup<SalesServiceTestStartup>();
                break;
            case "ApiGateway":
                builder.UseStartup<ApiGatewayTestStartup>();
                break;
            default:
                throw new ArgumentException($"Unknown service name: {_serviceName}");
        }
    }

    private void ReplaceDbContext<TContext>(IServiceCollection services) where TContext : DbContext
    {
        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<TContext>));
        if (descriptor != null)
        {
            services.Remove(descriptor);
        }

        services.AddDbContext<TContext>(options =>
        {
            options.UseSqlServer(_containerSetup.SqlConnectionString);
        });
    }

    public async Task InitializeAsync()
    {
        // Ensure database is created and migrated
        using var scope = Services.CreateScope();
        
        var inventoryContext = scope.ServiceProvider.GetService<InventoryDbContext>();
        if (inventoryContext != null)
        {
            await inventoryContext.Database.EnsureCreatedAsync();
        }

        var salesContext = scope.ServiceProvider.GetService<SalesDbContext>();
        if (salesContext != null)
        {
            await salesContext.Database.EnsureCreatedAsync();
        }

        var authContext = scope.ServiceProvider.GetService<AuthDbContext>();
        if (authContext != null)
        {
            await authContext.Database.EnsureCreatedAsync();
        }
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
    }
}