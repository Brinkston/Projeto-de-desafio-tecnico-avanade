using AuthService.Filters;
using AuthService.Models;
using AuthService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Models.DTOs;

namespace AuthService.Controllers;

[ApiController]
[Route("api/[controller]")]
[ModelValidationFilter]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IUserService userService, ILogger<AuthController> logger)
    {
        _userService = userService;
        _logger = logger;
    }

    /// <summary>
    /// Register a new user
    /// </summary>
    /// <param name="registerDto">Registration details</param>
    /// <returns>Authentication response with JWT token</returns>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterDto registerDto)
    {
        var result = await _userService.RegisterAsync(registerDto);
        _logger.LogInformation("User {Username} registered successfully", registerDto.Username);
        return Ok(result);
    }

    /// <summary>
    /// Register a new user with enhanced validation
    /// </summary>
    /// <param name="registerDto">Enhanced registration details</param>
    /// <returns>Authentication response with JWT token</returns>
    [HttpPost("register/enhanced")]
    public async Task<ActionResult<AuthResponseDto>> RegisterEnhanced([FromBody] EnhancedRegisterDto registerDto)
    {
        // Convert to standard DTO for service layer
        var standardDto = new RegisterDto
        {
            Username = registerDto.Username,
            Email = registerDto.Email,
            Password = registerDto.Password,
            ConfirmPassword = registerDto.ConfirmPassword
        };

        var result = await _userService.RegisterAsync(standardDto);
        _logger.LogInformation("User {Username} registered successfully with enhanced validation", registerDto.Username);
        return Ok(result);
    }

    /// <summary>
    /// Authenticate user and return JWT token
    /// </summary>
    /// <param name="loginDto">Login credentials</param>
    /// <returns>Authentication response with JWT token</returns>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto loginDto)
    {
        var result = await _userService.LoginAsync(loginDto);
        _logger.LogInformation("User {Username} logged in successfully", loginDto.Username);
        return Ok(result);
    }

    /// <summary>
    /// Authenticate user with enhanced validation
    /// </summary>
    /// <param name="loginDto">Enhanced login credentials</param>
    /// <returns>Authentication response with JWT token</returns>
    [HttpPost("login/enhanced")]
    public async Task<ActionResult<AuthResponseDto>> LoginEnhanced([FromBody] EnhancedLoginDto loginDto)
    {
        // Convert to standard DTO for service layer
        var standardDto = new LoginDto
        {
            Username = loginDto.Username,
            Password = loginDto.Password
        };

        var result = await _userService.LoginAsync(standardDto);
        _logger.LogInformation("User {Username} logged in successfully with enhanced validation", loginDto.Username);
        return Ok(result);
    }

    /// <summary>
    /// Validate JWT token (for other services)
    /// </summary>
    /// <returns>User information if token is valid</returns>
    [HttpGet("validate")]
    [Authorize]
    public async Task<ActionResult<UserDto>> ValidateToken()
    {
        // Get user ID from JWT token claims
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new { message = "Invalid token" });
        }

        var user = await _userService.GetUserByIdAsync(userId);
        if (user == null)
        {
            return Unauthorized(new { message = "User not found" });
        }

        return Ok(new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            Roles = user.Roles
        });
    }
}