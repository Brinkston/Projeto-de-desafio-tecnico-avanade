using System.Security.Claims;

namespace Shared.Authentication.Services;

/// <summary>
/// Interface for JWT token operations
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Generates a JWT token for the specified user
    /// </summary>
    /// <param name="userId">User ID</param>
    /// <param name="username">Username</param>
    /// <param name="email">User email</param>
    /// <param name="roles">User roles</param>
    /// <returns>JWT token</returns>
    string GenerateToken(int userId, string username, string email, IEnumerable<string> roles);
    
    /// <summary>
    /// Generates a refresh token
    /// </summary>
    /// <returns>Refresh token</returns>
    string GenerateRefreshToken();
    
    /// <summary>
    /// Validates a JWT token and returns the claims principal
    /// </summary>
    /// <param name="token">JWT token to validate</param>
    /// <returns>Claims principal if valid, null otherwise</returns>
    ClaimsPrincipal? ValidateToken(string token);
    
    /// <summary>
    /// Gets the user ID from a JWT token
    /// </summary>
    /// <param name="token">JWT token</param>
    /// <returns>User ID if valid, null otherwise</returns>
    int? GetUserIdFromToken(string token);
    
    /// <summary>
    /// Gets the username from a JWT token
    /// </summary>
    /// <param name="token">JWT token</param>
    /// <returns>Username if valid, null otherwise</returns>
    string? GetUsernameFromToken(string token);
    
    /// <summary>
    /// Checks if a token is expired
    /// </summary>
    /// <param name="token">JWT token</param>
    /// <returns>True if expired, false otherwise</returns>
    bool IsTokenExpired(string token);
}