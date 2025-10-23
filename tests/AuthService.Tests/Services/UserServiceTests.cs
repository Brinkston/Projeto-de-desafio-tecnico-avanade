using AuthService.Data;
using AuthService.Services;
using Microsoft.EntityFrameworkCore;
using Moq;
using Shared.Authentication.Services;
using Shared.Models.DTOs;
using Shared.Models.Entities;
using Xunit;

namespace AuthService.Tests.Services;

public class UserServiceTests : IDisposable
{
    private readonly AuthDbContext _context;
    private readonly Mock<IJwtTokenService> _mockJwtTokenService;
    private readonly UserService _userService;

    public UserServiceTests()
    {
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new AuthDbContext(options);
        _mockJwtTokenService = new Mock<IJwtTokenService>();
        _userService = new UserService(_context, _mockJwtTokenService.Object);
    }

    [Fact]
    public async Task RegisterAsync_WithValidData_CreatesUserAndReturnsAuthResponse()
    {
        // Arrange
        var registerDto = new RegisterDto
        {
            Username = "testuser",
            Email = "test@example.com",
            Password = "password123",
            ConfirmPassword = "password123"
        };

        var expectedToken = "test.jwt.token";
        var expectedRefreshToken = "refresh-token";

        _mockJwtTokenService.Setup(x => x.GenerateToken(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>()))
            .Returns(expectedToken);
        _mockJwtTokenService.Setup(x => x.GenerateRefreshToken())
            .Returns(expectedRefreshToken);

        // Act
        var result = await _userService.RegisterAsync(registerDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedToken, result.Token);
        Assert.Equal(expectedRefreshToken, result.RefreshToken);
        Assert.Equal(registerDto.Username, result.User.Username);
        Assert.Equal(registerDto.Email, result.User.Email);
        Assert.Contains("Customer", result.User.Roles);

        // Verify user was saved to database
        var savedUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == registerDto.Username);
        Assert.NotNull(savedUser);
        Assert.Equal(registerDto.Username, savedUser.Username);
        Assert.Equal(registerDto.Email, savedUser.Email);
        Assert.NotEqual(registerDto.Password, savedUser.PasswordHash); // Password should be hashed
        Assert.True(BCrypt.Net.BCrypt.Verify(registerDto.Password, savedUser.PasswordHash));
    }

    [Fact]
    public async Task RegisterAsync_WithExistingUsername_ThrowsInvalidOperationException()
    {
        // Arrange
        var existingUser = new User
        {
            Username = "existinguser",
            Email = "existing@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123"),
            Roles = new List<string> { "Customer" }
        };
        _context.Users.Add(existingUser);
        await _context.SaveChangesAsync();

        var registerDto = new RegisterDto
        {
            Username = "existinguser",
            Email = "newemail@example.com",
            Password = "password123",
            ConfirmPassword = "password123"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _userService.RegisterAsync(registerDto));
        Assert.Equal("User with this username or email already exists", exception.Message);
    }

    [Fact]
    public async Task RegisterAsync_WithExistingEmail_ThrowsInvalidOperationException()
    {
        // Arrange
        var existingUser = new User
        {
            Username = "existinguser",
            Email = "existing@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123"),
            Roles = new List<string> { "Customer" }
        };
        _context.Users.Add(existingUser);
        await _context.SaveChangesAsync();

        var registerDto = new RegisterDto
        {
            Username = "newuser",
            Email = "existing@example.com",
            Password = "password123",
            ConfirmPassword = "password123"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _userService.RegisterAsync(registerDto));
        Assert.Equal("User with this username or email already exists", exception.Message);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsAuthResponse()
    {
        // Arrange
        var password = "password123";
        var user = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Roles = new List<string> { "Customer" }
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var loginDto = new LoginDto
        {
            Username = "testuser",
            Password = password
        };

        var expectedToken = "test.jwt.token";
        var expectedRefreshToken = "refresh-token";

        _mockJwtTokenService.Setup(x => x.GenerateToken(user.Id, user.Username, user.Email, user.Roles))
            .Returns(expectedToken);
        _mockJwtTokenService.Setup(x => x.GenerateRefreshToken())
            .Returns(expectedRefreshToken);

        // Act
        var result = await _userService.LoginAsync(loginDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedToken, result.Token);
        Assert.Equal(expectedRefreshToken, result.RefreshToken);
        Assert.Equal(user.Id, result.User.Id);
        Assert.Equal(user.Username, result.User.Username);
        Assert.Equal(user.Email, result.User.Email);
        Assert.Equal(user.Roles, result.User.Roles);
    }

    [Fact]
    public async Task LoginAsync_WithInvalidUsername_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var loginDto = new LoginDto
        {
            Username = "nonexistentuser",
            Password = "password123"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _userService.LoginAsync(loginDto));
        Assert.Equal("Invalid username or password", exception.Message);
    }

    [Fact]
    public async Task LoginAsync_WithInvalidPassword_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("correctpassword"),
            Roles = new List<string> { "Customer" }
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var loginDto = new LoginDto
        {
            Username = "testuser",
            Password = "wrongpassword"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _userService.LoginAsync(loginDto));
        Assert.Equal("Invalid username or password", exception.Message);
    }

    [Fact]
    public async Task GetUserByIdAsync_WithExistingUser_ReturnsUser()
    {
        // Arrange
        var user = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            Roles = new List<string> { "Customer" }
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _userService.GetUserByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
        Assert.Equal(user.Username, result.Username);
        Assert.Equal(user.Email, result.Email);
    }

    [Fact]
    public async Task GetUserByIdAsync_WithNonExistingUser_ReturnsNull()
    {
        // Act
        var result = await _userService.GetUserByIdAsync(999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetUserByUsernameAsync_WithExistingUser_ReturnsUser()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            Roles = new List<string> { "Customer" }
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _userService.GetUserByUsernameAsync("testuser");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(user.Username, result.Username);
        Assert.Equal(user.Email, result.Email);
    }

    [Fact]
    public async Task GetUserByUsernameAsync_WithNonExistingUser_ReturnsNull()
    {
        // Act
        var result = await _userService.GetUserByUsernameAsync("nonexistentuser");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetUserByEmailAsync_WithExistingUser_ReturnsUser()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            Roles = new List<string> { "Customer" }
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _userService.GetUserByEmailAsync("test@example.com");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(user.Username, result.Username);
        Assert.Equal(user.Email, result.Email);
    }

    [Fact]
    public async Task GetUserByEmailAsync_WithNonExistingUser_ReturnsNull()
    {
        // Act
        var result = await _userService.GetUserByEmailAsync("nonexistent@example.com");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task UserExistsAsync_WithExistingUsername_ReturnsTrue()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            Roles = new List<string> { "Customer" }
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _userService.UserExistsAsync("testuser", "different@example.com");

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task UserExistsAsync_WithExistingEmail_ReturnsTrue()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            Roles = new List<string> { "Customer" }
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _userService.UserExistsAsync("differentuser", "test@example.com");

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task UserExistsAsync_WithNonExistingUsernameAndEmail_ReturnsFalse()
    {
        // Act
        var result = await _userService.UserExistsAsync("nonexistentuser", "nonexistent@example.com");

        // Assert
        Assert.False(result);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}