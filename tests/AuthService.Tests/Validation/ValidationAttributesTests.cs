using AuthService.Validation;
using Xunit;

namespace AuthService.Tests.Validation;

public class ValidationAttributesTests
{
    [Theory]
    [InlineData("Password123!", true)]
    [InlineData("MySecure@Pass1", true)]
    [InlineData("Complex#Pass9", true)]
    [InlineData("StrongPass1@", true)]
    [InlineData("password123!", false)] // No uppercase
    [InlineData("PASSWORD123!", false)] // No lowercase
    [InlineData("Password!", false)] // No digit
    [InlineData("Password123", false)] // No special character
    [InlineData("Pass1!", false)] // Too short
    [InlineData("", false)] // Empty
    [InlineData(null, false)] // Null
    public void StrongPasswordAttribute_ValidatesPasswordCorrectly(string password, bool expected)
    {
        // Arrange
        var attribute = new StrongPasswordAttribute();

        // Act
        var result = attribute.IsValid(password);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void StrongPasswordAttribute_FormatErrorMessage_ReturnsCorrectMessage()
    {
        // Arrange
        var attribute = new StrongPasswordAttribute();

        // Act
        var message = attribute.FormatErrorMessage("Password");

        // Assert
        Assert.Contains("Password must be at least 8 characters long", message);
        Assert.Contains("uppercase letter", message);
        Assert.Contains("lowercase letter", message);
        Assert.Contains("digit", message);
        Assert.Contains("special character", message);
    }

    [Theory]
    [InlineData("validuser", true)]
    [InlineData("user123", true)]
    [InlineData("user_name", true)]
    [InlineData("user-name", true)]
    [InlineData("User123", true)]
    [InlineData("user@name", false)] // Contains @
    [InlineData("user name", false)] // Contains space
    [InlineData("user.name", false)] // Contains dot
    [InlineData("user#name", false)] // Contains #
    [InlineData("", false)] // Empty
    [InlineData(null, false)] // Null
    public void ValidUsernameAttribute_ValidatesUsernameCorrectly(string username, bool expected)
    {
        // Arrange
        var attribute = new ValidUsernameAttribute();

        // Act
        var result = attribute.IsValid(username);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ValidUsernameAttribute_FormatErrorMessage_ReturnsCorrectMessage()
    {
        // Arrange
        var attribute = new ValidUsernameAttribute();

        // Act
        var message = attribute.FormatErrorMessage("Username");

        // Assert
        Assert.Equal("Username can only contain letters, numbers, underscores, and hyphens.", message);
    }

    [Theory]
    [InlineData("user@gmail.com", true)]
    [InlineData("test@outlook.com", true)]
    [InlineData("admin@company.org", true)]
    [InlineData("user@10minutemail.com", false)] // Disposable
    [InlineData("test@guerrillamail.com", false)] // Disposable
    [InlineData("admin@mailinator.com", false)] // Disposable
    [InlineData("user@tempmail.org", false)] // Disposable
    [InlineData("test@throwaway.email", false)] // Disposable
    [InlineData("", true)] // Empty - let EmailAddress attribute handle
    [InlineData(null, true)] // Null - let EmailAddress attribute handle
    [InlineData("invalid-email", true)] // Invalid format - let EmailAddress attribute handle
    public void NotDisposableEmailAttribute_ValidatesEmailCorrectly(string email, bool expected)
    {
        // Arrange
        var attribute = new NotDisposableEmailAttribute();

        // Act
        var result = attribute.IsValid(email);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void NotDisposableEmailAttribute_FormatErrorMessage_ReturnsCorrectMessage()
    {
        // Arrange
        var attribute = new NotDisposableEmailAttribute();

        // Act
        var message = attribute.FormatErrorMessage("Email");

        // Assert
        Assert.Equal("Email cannot be from a disposable email provider.", message);
    }

    [Theory]
    [InlineData("USER@10MINUTEMAIL.COM", false)] // Case insensitive check
    [InlineData("test@GUERRILLAMAIL.COM", false)] // Case insensitive check
    [InlineData("admin@Gmail.Com", true)] // Case insensitive but valid
    public void NotDisposableEmailAttribute_IsCaseInsensitive(string email, bool expected)
    {
        // Arrange
        var attribute = new NotDisposableEmailAttribute();

        // Act
        var result = attribute.IsValid(email);

        // Assert
        Assert.Equal(expected, result);
    }
}