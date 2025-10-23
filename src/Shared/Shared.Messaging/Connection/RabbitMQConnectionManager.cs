using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Messaging.Configuration;

namespace Shared.Messaging.Connection;

/// <summary>
/// Manages RabbitMQ connections with automatic reconnection
/// </summary>
public class RabbitMQConnectionManager : IRabbitMQConnectionManager
{
    private readonly RabbitMQSettings _settings;
    private readonly ILogger<RabbitMQConnectionManager> _logger;
    private IConnection? _connection;
    private readonly object _lock = new();
    private bool _disposed = false;

    public RabbitMQConnectionManager(RabbitMQSettings settings, ILogger<RabbitMQConnectionManager> logger)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public bool IsConnected => _connection?.IsOpen == true;

    public IConnection GetConnection()
    {
        if (IsConnected)
            return _connection!;

        lock (_lock)
        {
            if (IsConnected)
                return _connection!;

            CreateConnection();
            return _connection!;
        }
    }

    public IModel CreateChannel()
    {
        var connection = GetConnection();
        var channel = connection.CreateModel();
        
        // Set up basic channel properties
        channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);
        
        return channel;
    }

    private void CreateConnection()
    {
        try
        {
            var factory = new ConnectionFactory();
            factory.Uri = new Uri(_settings.ConnectionString);
            factory.AutomaticRecoveryEnabled = true;
            factory.NetworkRecoveryInterval = TimeSpan.FromSeconds(10);
            factory.RequestedConnectionTimeout = TimeSpan.FromSeconds(_settings.ConnectionTimeoutSeconds);

            _connection = factory.CreateConnection();
            
            _connection.ConnectionShutdown += OnConnectionShutdown;
            _connection.CallbackException += OnCallbackException;
            _connection.ConnectionBlocked += OnConnectionBlocked;
            _connection.ConnectionUnblocked += OnConnectionUnblocked;

            _logger.LogInformation("RabbitMQ connection established successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create RabbitMQ connection");
            throw;
        }
    }

    private void OnConnectionShutdown(object? sender, ShutdownEventArgs e)
    {
        if (_disposed) return;
        
        _logger.LogWarning("RabbitMQ connection shutdown: {Reason}", e.ReplyText);
    }

    private void OnCallbackException(object? sender, CallbackExceptionEventArgs e)
    {
        if (_disposed) return;
        
        _logger.LogError(e.Exception, "RabbitMQ callback exception occurred");
    }

    private void OnConnectionBlocked(object? sender, ConnectionBlockedEventArgs e)
    {
        if (_disposed) return;
        
        _logger.LogWarning("RabbitMQ connection blocked: {Reason}", e.Reason);
    }

    private void OnConnectionUnblocked(object? sender, EventArgs e)
    {
        if (_disposed) return;
        
        _logger.LogInformation("RabbitMQ connection unblocked");
    }

    public void Dispose()
    {
        if (_disposed) return;

        _disposed = true;

        try
        {
            _connection?.Close();
            _connection?.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disposing RabbitMQ connection");
        }
    }
}