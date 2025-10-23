using RabbitMQ.Client;

namespace Shared.Messaging.Connection;

/// <summary>
/// Interface for managing RabbitMQ connections
/// </summary>
public interface IRabbitMQConnectionManager : IDisposable
{
    /// <summary>
    /// Gets a connection to RabbitMQ
    /// </summary>
    /// <returns>RabbitMQ connection</returns>
    IConnection GetConnection();
    
    /// <summary>
    /// Creates a new channel from the connection
    /// </summary>
    /// <returns>RabbitMQ channel</returns>
    IModel CreateChannel();
    
    /// <summary>
    /// Checks if the connection is open and healthy
    /// </summary>
    /// <returns>True if connection is healthy</returns>
    bool IsConnected { get; }
}