using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ApiGateway.Tests;

/// <summary>
/// Custom WebApplicationFactory for API Gateway integration tests
/// </summary>
public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((context, config) =>
        {
            // Clear existing configuration
            config.Sources.Clear();
            
            // Add test-specific configuration
            var testConfigPath = Path.Combine(context.HostingEnvironment.ContentRootPath, "..", "..", "tests", "ApiGateway.Tests", "ocelot.Test.json");
            
            config.AddJsonFile("appsettings.json", optional: true)
                  .AddJsonFile(testConfigPath, optional: false, reloadOnChange: true)
                  .AddInMemoryCollection(new Dictionary<string, string?>
                  {
                      ["JWT:SecretKey"] = "test-secret-key-that-is-long-enough-for-hmac-sha256-algorithm",
                      ["JWT:Issuer"] = "test-issuer",
                      ["JWT:Audience"] = "test-audience",
                      ["JWT:ClockSkewMinutes"] = "5"
                  });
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
        });

        builder.UseEnvironment("Test");
    }
}