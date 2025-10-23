using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace ApiGateway.Extensions;

/// <summary>
/// Extension methods for service collection configuration
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Configures JWT authentication for the API Gateway
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configuration">Configuration</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection("JWT");
        var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey is required");
        var key = Encoding.UTF8.GetBytes(secretKey);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer("Bearer", options =>
            {
                options.RequireHttpsMetadata = false; // Set to true in production
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings["Issuer"] ?? "ecommerce-platform",
                    ValidateAudience = true,
                    ValidAudience = jwtSettings["Audience"] ?? "ecommerce-clients",
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(int.Parse(jwtSettings["ClockSkewMinutes"] ?? "5"))
                };

                // Enhanced JWT events for better error handling
                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                        logger.LogWarning("JWT Authentication failed: {Error}", context.Exception.Message);
                        
                        if (context.Exception.GetType() == typeof(SecurityTokenExpiredException))
                        {
                            context.Response.Headers["Token-Expired"] = "true";
                        }
                        return Task.CompletedTask;
                    },
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        context.Response.StatusCode = 401;
                        context.Response.ContentType = "application/json";
                        
                        var result = System.Text.Json.JsonSerializer.Serialize(new
                        {
                            error = new
                            {
                                code = "UNAUTHORIZED",
                                message = "Authentication required. Please provide a valid JWT token.",
                                timestamp = DateTime.UtcNow
                            }
                        });
                        
                        return context.Response.WriteAsync(result);
                    },
                    OnForbidden = context =>
                    {
                        context.Response.StatusCode = 403;
                        context.Response.ContentType = "application/json";
                        
                        var result = System.Text.Json.JsonSerializer.Serialize(new
                        {
                            error = new
                            {
                                code = "FORBIDDEN",
                                message = "Insufficient permissions to access this resource.",
                                timestamp = DateTime.UtcNow
                            }
                        });
                        
                        return context.Response.WriteAsync(result);
                    }
                };
            });

        return services;
    }

    /// <summary>
    /// Configures CORS policies for the API Gateway
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="environment">Web host environment</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddGatewayCors(this IServiceCollection services, IWebHostEnvironment environment)
    {
        services.AddCors(options =>
        {
            options.AddPolicy("ProductionCors", policy =>
            {
                policy.WithOrigins(
                        "http://localhost:3000",    // React dev server
                        "http://localhost:4200",    // Angular dev server
                        "https://localhost:3000",   // React dev server (HTTPS)
                        "https://localhost:4200"    // Angular dev server (HTTPS)
                    )
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials()
                    .WithExposedHeaders("X-Correlation-ID", "Token-Expired");
            });
            
            options.AddPolicy("DevelopmentCors", policy =>
            {
                policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader()
                      .WithExposedHeaders("X-Correlation-ID", "Token-Expired");
            });
        });

        return services;
    }
}