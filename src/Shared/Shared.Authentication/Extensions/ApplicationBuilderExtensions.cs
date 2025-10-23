using Microsoft.AspNetCore.Builder;
using Shared.Authentication.Middleware;

namespace Shared.Authentication.Extensions;

/// <summary>
/// Extension methods for configuring authentication middleware
/// </summary>
public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Adds JWT authentication middleware to the application pipeline
    /// </summary>
    /// <param name="app">Application builder</param>
    /// <returns>Application builder for chaining</returns>
    public static IApplicationBuilder UseJwtAuthentication(this IApplicationBuilder app)
    {
        app.UseMiddleware<JwtAuthenticationMiddleware>();
        return app;
    }

    /// <summary>
    /// Adds standard authentication and authorization middleware
    /// </summary>
    /// <param name="app">Application builder</param>
    /// <returns>Application builder for chaining</returns>
    public static IApplicationBuilder UseStandardAuthentication(this IApplicationBuilder app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }
}