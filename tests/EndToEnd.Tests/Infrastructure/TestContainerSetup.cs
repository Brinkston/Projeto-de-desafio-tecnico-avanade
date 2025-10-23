using Testcontainers.MsSql;
using Testcontainers.RabbitMq;
using DotNet.Testcontainers.Builders;
using Xunit;

namespace EndToEnd.Tests.Infrastructure;

/// <summary>
/// Manages test containers for end-to-end integration tests
/// </summary>
public class TestContainerSetup : IAsyncLifetime
{
    public MsSqlContainer SqlServerContainer { get; private set; } = null!;
    public RabbitMqContainer RabbitMqContainer { get; private set; } = null!;

    public string SqlConnectionString => SqlServerContainer.GetConnectionString();
    public string RabbitMqConnectionString => $"amqp://guest:guest@{RabbitMqContainer.Hostname}:{RabbitMqContainer.GetMappedPublicPort(5672)}/";

    public async Task InitializeAsync()
    {
        // Setup SQL Server container
        SqlServerContainer = new MsSqlBuilder()
            .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
            .WithPassword("Test123!")
            .WithEnvironment("ACCEPT_EULA", "Y")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(1433))
            .Build();

        // Setup RabbitMQ container
        RabbitMqContainer = new RabbitMqBuilder()
            .WithImage("rabbitmq:3-management")
            .WithUsername("guest")
            .WithPassword("guest")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(5672))
            .Build();

        // Start containers in parallel
        await Task.WhenAll(
            SqlServerContainer.StartAsync(),
            RabbitMqContainer.StartAsync()
        );

        // Wait a bit for services to be fully ready
        await Task.Delay(2000);
    }

    public async Task DisposeAsync()
    {
        if (SqlServerContainer != null)
            await SqlServerContainer.DisposeAsync();
        
        if (RabbitMqContainer != null)
            await RabbitMqContainer.DisposeAsync();
    }
}