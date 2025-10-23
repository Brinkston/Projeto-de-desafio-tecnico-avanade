using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Messaging.Configuration;
using Shared.Messaging.Connection;
using Shared.Messaging.Consumers;
using Shared.Messaging.Publishers;

namespace Shared.Messaging.Extensions;

/// <summary>
/// Extension methods for registering messaging services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds RabbitMQ messaging services to the service collection
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configuration">Configuration</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddRabbitMQMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        // Bind RabbitMQ settings
        var rabbitMQSettings = new RabbitMQSettings();
        configuration.GetSection(RabbitMQSettings.SectionName).Bind(rabbitMQSettings);
        services.AddSingleton(rabbitMQSettings);

        // Register connection manager
        services.AddSingleton<IRabbitMQConnectionManager, RabbitMQConnectionManager>();

        // Register message publisher
        services.AddScoped<IMessagePublisher, RabbitMQMessagePublisher>();

        return services;
    }

    /// <summary>
    /// Adds a message consumer for the specified message type
    /// </summary>
    /// <typeparam name="T">Type of message to consume</typeparam>
    /// <param name="services">Service collection</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddMessageConsumer<T>(this IServiceCollection services) 
        where T : class, Contracts.IMessage
    {
        services.AddScoped<IMessageConsumer, RabbitMQMessageConsumer<T>>();
        return services;
    }

    /// <summary>
    /// Adds a message handler for the specified message type
    /// </summary>
    /// <typeparam name="TMessage">Type of message to handle</typeparam>
    /// <typeparam name="THandler">Type of handler implementation</typeparam>
    /// <param name="services">Service collection</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddMessageHandler<TMessage, THandler>(this IServiceCollection services)
        where TMessage : class, Contracts.IMessage
        where THandler : class, IMessageHandler<TMessage>
    {
        services.AddScoped<IMessageHandler<TMessage>, THandler>();
        return services;
    }
}