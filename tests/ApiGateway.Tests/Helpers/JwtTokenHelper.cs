using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ApiGateway.Tests.Helpers;

/// <summary>
/// Helper class for generating JWT tokens for testing
/// </summary>
public static class JwtTokenHelper
{
    private const string SecretKey = "test-secret-key-that-is-long-enough-for-hmac-sha256-algorithm";
    private const string Issuer = "test-issuer";
    private const string Audience = "test-audience";

    /// <summary>
    /// Generates a valid JWT token for testing
    /// </summary>
    /// <param name="userId">User ID to include in token</param>
    /// <param name="email">Email to include in token</param>
    /// <param name="roles">Roles to include in token</param>
    /// <param name="expirationMinutes">Token expiration in minutes</param>
    /// <returns>JWT token string</returns>
    public static string GenerateValidToken(
        string userId = "test-user-123",
        string email = "test@example.com",
        string[]? roles = null,
        int expirationMinutes = 60)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Email, email),
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        if (roles != null)
        {
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }
        }

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expirationMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// Generates an expired JWT token for testing
    /// </summary>
    /// <param name="userId">User ID to include in token</param>
    /// <param name="email">Email to include in token</param>
    /// <returns>Expired JWT token string</returns>
    public static string GenerateExpiredToken(
        string userId = "test-user-123",
        string email = "test@example.com")
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Email, email),
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.AddMinutes(-120).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(-60), // Expired 1 hour ago
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// Generates an invalid JWT token for testing
    /// </summary>
    /// <returns>Invalid JWT token string</returns>
    public static string GenerateInvalidToken()
    {
        return "invalid.jwt.token";
    }
}