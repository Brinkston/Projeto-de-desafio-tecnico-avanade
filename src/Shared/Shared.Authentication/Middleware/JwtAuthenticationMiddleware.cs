using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Shared.Authentication.Services;
using System.Net;

namespace Shared.Authentication.Middleware;

/// <summary>
/// Middleware for JWT authentication
/// </summary>
public class JwtAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ILogger<JwtAuthenticationMiddleware> _logger;

    public JwtAuthenticationMiddleware(
        RequestDelegate next,
        IJwtTokenService jwtTokenService,
        ILogger<JwtAuthenticationMiddleware> logger)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _jwtTokenService = jwtTokenService ?? throw new ArgumentNullException(nameof(jwtTokenService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var token = ExtractTokenFromRequest(context.Request);
        
        if (!string.IsNullOrEmpty(token))
        {
            var principal = _jwtTokenService.ValidateToken(token);
            if (principal != null)
            {
                context.User = principal;
                _logger.LogDebug("JWT token validated successfully for user: {Username}", 
                    principal.Identity?.Name);
            }
            else
            {
                _logger.LogWarning("Invalid JWT token provided");
            }
        }

        await _next(context);
    }

    private string? ExtractTokenFromRequest(HttpRequest request)
    {
        // Check Authorization header
        var authorizationHeader = request.Headers["Authorization"].FirstOrDefault();
        if (!string.IsNullOrEmpty(authorizationHeader) && authorizationHeader.StartsWith("Bearer "))
        {
            return authorizationHeader.Substring("Bearer ".Length).Trim();
        }

        // Check query parameter (for WebSocket connections, etc.)
        var tokenFromQuery = request.Query["access_token"].FirstOrDefault();
        if (!string.IsNullOrEmpty(tokenFromQuery))
        {
            return tokenFromQuery;
        }

        return null;
    }
}