using Shared.Authentication.Configuration;
using Shared.Authentication.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Xunit;

namespace AuthService.Tests.Services;

public class JwtTokenServiceTests
{
    private readonly JwtTokenService _jwtTokenService;
    private readonly JwtSettings _jwtSettings;

    public JwtTokenServiceTests()
    {
        _jwtSettings = new JwtSettings
        {
            SecretKey = "ThisIsATestSecretKeyThatIsLongEnoughForHS256Algorithm",
            Issuer = "test-issuer",
            Audience = "test-audience",
            ExpirationMinutes = 60,
            ClockSkewMinutes = 5
        };
        
        _jwtTokenService = new JwtTokenService(_jwtSettings);
    }

    [Fact]
    public void GenerateToken_WithValidUserData_ReturnsValidJwtToken()
    {
        // Arrange
        var userId = 1;
        var username = "testuser";
        var email = "test@example.com";
        var roles = new List<string> { "Customer" };

        // Act
        var token = _jwtTokenService.GenerateToken(userId, username, email, roles);

        // Assert
        Assert.NotNull(token);
        Assert.NotEmpty(token);
        
        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(token);
        
        Assert.Equal(_jwtSettings.Issuer, jwtToken.Issuer);
        Assert.Contains(_jwtSettings.Audience, jwtToken.Audiences);
        
        // Debug: Print all claims to understand the structure
        var allClaims = jwtToken.Claims.Select(c => $"{c.Type}: {c.Value}").ToList();
        
        // Look for claims using different possible claim types
        var userIdClaim = jwtToken.Claims.FirstOrDefault(c => 
            c.Type == ClaimTypes.NameIdentifier || 
            c.Type == "nameid" || 
            c.Type == "sub");
        Assert.NotNull(userIdClaim);
        Assert.Equal(userId.ToString(), userIdClaim.Value);
        
        var nameClaim = jwtToken.Claims.FirstOrDefault(c => 
            c.Type == ClaimTypes.Name || 
            c.Type == "unique_name" || 
            c.Type == "name");
        Assert.NotNull(nameClaim);
        Assert.Equal(username, nameClaim.Value);
        
        var emailClaim = jwtToken.Claims.FirstOrDefault(c => 
            c.Type == ClaimTypes.Email || 
            c.Type == "email");
        Assert.NotNull(emailClaim);
        Assert.Equal(email, emailClaim.Value);
        
        var roleClaim = jwtToken.Claims.FirstOrDefault(c => 
            c.Type == ClaimTypes.Role || 
            c.Type == "role");
        Assert.NotNull(roleClaim);
        Assert.Equal("Customer", roleClaim.Value);
    }

    [Fact]
    public void GenerateToken_WithMultipleRoles_IncludesAllRoles()
    {
        // Arrange
        var userId = 1;
        var username = "testuser";
        var email = "test@example.com";
        var roles = new List<string> { "Customer", "Admin" };

        // Act
        var token = _jwtTokenService.GenerateToken(userId, username, email, roles);

        // Assert
        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(token);
        
        var roleClaims = jwtToken.Claims.Where(c => 
            c.Type == ClaimTypes.Role || 
            c.Type == "role").Select(c => c.Value).ToList();
        
        // Debug: Print all claims to understand the structure
        var allClaims = jwtToken.Claims.Select(c => $"{c.Type}: {c.Value}").ToList();
        
        Assert.True(roleClaims.Count >= 2, $"Expected at least 2 role claims, but found {roleClaims.Count}. All claims: {string.Join(", ", allClaims)}");
        Assert.Contains("Customer", roleClaims);
        Assert.Contains("Admin", roleClaims);
    }

    [Fact]
    public void ValidateToken_WithValidToken_ReturnsClaimsPrincipal()
    {
        // Arrange
        var userId = 1;
        var username = "testuser";
        var email = "test@example.com";
        var roles = new List<string> { "Customer" };
        var token = _jwtTokenService.GenerateToken(userId, username, email, roles);

        // Act
        var principal = _jwtTokenService.ValidateToken(token);

        // Assert
        Assert.NotNull(principal);
        Assert.Equal(userId.ToString(), principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        Assert.Equal(username, principal.FindFirst(ClaimTypes.Name)?.Value);
        Assert.Equal(email, principal.FindFirst(ClaimTypes.Email)?.Value);
        Assert.Equal("Customer", principal.FindFirst(ClaimTypes.Role)?.Value);
    }

    [Fact]
    public void ValidateToken_WithInvalidToken_ReturnsNull()
    {
        // Arrange
        var invalidToken = "invalid.token.here";

        // Act
        var principal = _jwtTokenService.ValidateToken(invalidToken);

        // Assert
        Assert.Null(principal);
    }

    [Fact]
    public void GetUserIdFromToken_WithValidToken_ReturnsUserId()
    {
        // Arrange
        var userId = 123;
        var username = "testuser";
        var email = "test@example.com";
        var roles = new List<string> { "Customer" };
        var token = _jwtTokenService.GenerateToken(userId, username, email, roles);

        // Act
        var extractedUserId = _jwtTokenService.GetUserIdFromToken(token);

        // Assert
        Assert.Equal(userId, extractedUserId);
    }

    [Fact]
    public void GetUserIdFromToken_WithInvalidToken_ReturnsNull()
    {
        // Arrange
        var invalidToken = "invalid.token.here";

        // Act
        var userId = _jwtTokenService.GetUserIdFromToken(invalidToken);

        // Assert
        Assert.Null(userId);
    }

    [Fact]
    public void GetUsernameFromToken_WithValidToken_ReturnsUsername()
    {
        // Arrange
        var userId = 1;
        var username = "testuser";
        var email = "test@example.com";
        var roles = new List<string> { "Customer" };
        var token = _jwtTokenService.GenerateToken(userId, username, email, roles);

        // Act
        var extractedUsername = _jwtTokenService.GetUsernameFromToken(token);

        // Assert
        Assert.Equal(username, extractedUsername);
    }

    [Fact]
    public void GetUsernameFromToken_WithInvalidToken_ReturnsNull()
    {
        // Arrange
        var invalidToken = "invalid.token.here";

        // Act
        var username = _jwtTokenService.GetUsernameFromToken(invalidToken);

        // Assert
        Assert.Null(username);
    }

    [Fact]
    public void GenerateRefreshToken_ReturnsNonEmptyString()
    {
        // Act
        var refreshToken = _jwtTokenService.GenerateRefreshToken();

        // Assert
        Assert.NotNull(refreshToken);
        Assert.NotEmpty(refreshToken);
    }

    [Fact]
    public void GenerateRefreshToken_GeneratesTwoDifferentTokens()
    {
        // Act
        var refreshToken1 = _jwtTokenService.GenerateRefreshToken();
        var refreshToken2 = _jwtTokenService.GenerateRefreshToken();

        // Assert
        Assert.NotEqual(refreshToken1, refreshToken2);
    }

    [Fact]
    public void IsTokenExpired_WithValidToken_ReturnsFalse()
    {
        // Arrange
        var userId = 1;
        var username = "testuser";
        var email = "test@example.com";
        var roles = new List<string> { "Customer" };
        var token = _jwtTokenService.GenerateToken(userId, username, email, roles);

        // Act
        var isExpired = _jwtTokenService.IsTokenExpired(token);

        // Assert
        Assert.False(isExpired);
    }

    [Fact]
    public void IsTokenExpired_WithInvalidToken_ReturnsTrue()
    {
        // Arrange
        var invalidToken = "invalid.token.here";

        // Act
        var isExpired = _jwtTokenService.IsTokenExpired(invalidToken);

        // Assert
        Assert.True(isExpired);
    }
}