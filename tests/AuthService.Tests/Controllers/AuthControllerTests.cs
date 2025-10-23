using AuthService.Controllers;
using AuthService.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Shared.Models.DTOs;
using System.Security.Claims;
using Xunit;

namespace AuthService.Tests.Controllers;

public class AuthControllerTests
{
    private readonly Mock<IUserService> _mockUserService;
    private readonly Mock<ILogger<AuthController>> _mockLogger;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _mockUserService = new Mock<IUserService>();
        _mockLogger = new Mock<ILogger<AuthController>>();
        _controller = new AuthController(_mockUserService.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task Register_WithValidData_ReturnsOkWithAuthResponse()
    {
        // Arrange
        var registerDto = new RegisterDto
        {
            Username = "testuser",
            Email = "test@example.com",
            Password = "password123",
            ConfirmPassword = "password123"
        };

        var expectedResponse = new AuthResponseDto
        {
            Token = "test.jwt.token",
            RefreshToken = "refresh-token",
            ExpiresAt = DateTime.UtcNow.AddMinutes(60),
            User = new UserDto
            {
                Id = 1,
                Username = "testuser",
                Email = "test@example.com",
                Roles = new List<string> { "Customer" }
            }
        };

        _mockUserService.Setup(x => x.RegisterAsync(registerDto))
            .ReturnsAsync(expectedResponse);

        // Act
        var result = await _controller.Register(registerDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var authResponse = Assert.IsType<AuthResponseDto>(okResult.Value);
        Assert.Equal(expectedResponse.Token, authResponse.Token);
        Assert.Equal(expectedResponse.RefreshToken, authResponse.RefreshToken);
        Assert.Equal(expectedResponse.User.Username, authResponse.User.Username);
        Assert.Equal(expectedResponse.User.Email, authResponse.User.Email);
    }

    [Fact]
    public async Task Register_WithInvalidData_ThrowsException()
    {
        // Arrange
        var registerDto = new RegisterDto
        {
            Username = "existinguser",
            Email = "existing@example.com",
            Password = "password123",
            ConfirmPassword = "password123"
        };

        _mockUserService.Setup(x => x.RegisterAsync(registerDto))
            .ThrowsAsync(new InvalidOperationException("User with this username or email already exists"));

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _controller.Register(registerDto));
        Assert.Equal("User with this username or email already exists", exception.Message);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOkWithAuthResponse()
    {
        // Arrange
        var loginDto = new LoginDto
        {
            Username = "testuser",
            Password = "password123"
        };

        var expectedResponse = new AuthResponseDto
        {
            Token = "test.jwt.token",
            RefreshToken = "refresh-token",
            ExpiresAt = DateTime.UtcNow.AddMinutes(60),
            User = new UserDto
            {
                Id = 1,
                Username = "testuser",
                Email = "test@example.com",
                Roles = new List<string> { "Customer" }
            }
        };

        _mockUserService.Setup(x => x.LoginAsync(loginDto))
            .ReturnsAsync(expectedResponse);

        // Act
        var result = await _controller.Login(loginDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var authResponse = Assert.IsType<AuthResponseDto>(okResult.Value);
        Assert.Equal(expectedResponse.Token, authResponse.Token);
        Assert.Equal(expectedResponse.RefreshToken, authResponse.RefreshToken);
        Assert.Equal(expectedResponse.User.Username, authResponse.User.Username);
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ThrowsUnauthorizedException()
    {
        // Arrange
        var loginDto = new LoginDto
        {
            Username = "testuser",
            Password = "wrongpassword"
        };

        _mockUserService.Setup(x => x.LoginAsync(loginDto))
            .ThrowsAsync(new UnauthorizedAccessException("Invalid username or password"));

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _controller.Login(loginDto));
        Assert.Equal("Invalid username or password", exception.Message);
    }

    [Fact]
    public async Task ValidateToken_WithValidToken_ReturnsOkWithUserDto()
    {
        // Arrange
        var userId = 1;
        var user = new Shared.Models.Entities.User
        {
            Id = userId,
            Username = "testuser",
            Email = "test@example.com",
            Roles = new List<string> { "Customer" }
        };

        _mockUserService.Setup(x => x.GetUserByIdAsync(userId))
            .ReturnsAsync(user);

        // Set up the controller context with claims
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, "testuser"),
            new Claim(ClaimTypes.Email, "test@example.com")
        };
        var identity = new ClaimsIdentity(claims, "Bearer");
        var principal = new ClaimsPrincipal(identity);

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = principal
            }
        };

        // Act
        var result = await _controller.ValidateToken();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var userDto = Assert.IsType<UserDto>(okResult.Value);
        Assert.Equal(user.Id, userDto.Id);
        Assert.Equal(user.Username, userDto.Username);
        Assert.Equal(user.Email, userDto.Email);
        Assert.Equal(user.Roles, userDto.Roles);
    }

    [Fact]
    public async Task ValidateToken_WithInvalidUserId_ReturnsUnauthorized()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "invalid"),
            new Claim(ClaimTypes.Name, "testuser")
        };
        var identity = new ClaimsIdentity(claims, "Bearer");
        var principal = new ClaimsPrincipal(identity);

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = principal
            }
        };

        // Act
        var result = await _controller.ValidateToken();

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = unauthorizedResult.Value;
        Assert.NotNull(response);
    }

    [Fact]
    public async Task ValidateToken_WithNonExistentUser_ReturnsUnauthorized()
    {
        // Arrange
        var userId = 999;
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, "testuser")
        };
        var identity = new ClaimsIdentity(claims, "Bearer");
        var principal = new ClaimsPrincipal(identity);

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = principal
            }
        };

        _mockUserService.Setup(x => x.GetUserByIdAsync(userId))
            .ReturnsAsync((Shared.Models.Entities.User?)null);

        // Act
        var result = await _controller.ValidateToken();

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = unauthorizedResult.Value;
        Assert.NotNull(response);
    }

    [Fact]
    public async Task ValidateToken_WithMissingUserIdClaim_ReturnsUnauthorized()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, "testuser"),
            new Claim(ClaimTypes.Email, "test@example.com")
        };
        var identity = new ClaimsIdentity(claims, "Bearer");
        var principal = new ClaimsPrincipal(identity);

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = principal
            }
        };

        // Act
        var result = await _controller.ValidateToken();

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = unauthorizedResult.Value;
        Assert.NotNull(response);
    }
}