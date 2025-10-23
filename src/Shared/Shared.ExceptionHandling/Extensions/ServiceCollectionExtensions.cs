using Microsoft.Extensions.DependencyInjection;
using Shared.ExceptionHandling.Middleware;

namespace Shared.ExceptionHandling.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds global exception handling services to the DI container
    /// </summary>
    public static IServiceCollection AddGlobalExceptionHandling(this IServiceCollection services)
    {
        services.AddScoped<GlobalExceptionMiddleware>();
        return services;
    }
}