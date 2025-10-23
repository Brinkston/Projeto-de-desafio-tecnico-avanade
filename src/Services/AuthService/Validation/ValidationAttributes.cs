using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace AuthService.Validation;

/// <summary>
/// Validates that a password meets security requirements
/// </summary>
public class StrongPasswordAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is not string password)
            return false;

        if (string.IsNullOrWhiteSpace(password))
            return false;

        // At least 8 characters, one uppercase, one lowercase, one digit, one special character
        var regex = new Regex(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&#+\-_])[A-Za-z\d@$!%*?&#+\-_]{8,}$");
        return regex.IsMatch(password);
    }

    public override string FormatErrorMessage(string name)
    {
        return $"{name} must be at least 8 characters long and contain at least one uppercase letter, one lowercase letter, one digit, and one special character.";
    }
}

/// <summary>
/// Validates that a username contains only allowed characters
/// </summary>
public class ValidUsernameAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is not string username)
            return false;

        if (string.IsNullOrWhiteSpace(username))
            return false;

        // Only alphanumeric characters, underscores, and hyphens
        var regex = new Regex(@"^[a-zA-Z0-9_-]+$");
        return regex.IsMatch(username);
    }

    public override string FormatErrorMessage(string name)
    {
        return $"{name} can only contain letters, numbers, underscores, and hyphens.";
    }
}

/// <summary>
/// Validates that an email is not from a disposable email provider
/// </summary>
public class NotDisposableEmailAttribute : ValidationAttribute
{
    private static readonly HashSet<string> DisposableEmailDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        "10minutemail.com",
        "guerrillamail.com",
        "mailinator.com",
        "tempmail.org",
        "throwaway.email"
    };

    public override bool IsValid(object? value)
    {
        if (value is not string email)
            return true; // Let EmailAddress attribute handle null/invalid format

        if (string.IsNullOrWhiteSpace(email))
            return true;

        var emailParts = email.Split('@');
        if (emailParts.Length != 2)
            return true; // Let EmailAddress attribute handle invalid format

        var domain = emailParts[1].ToLowerInvariant();
        return !DisposableEmailDomains.Contains(domain);
    }

    public override string FormatErrorMessage(string name)
    {
        return $"{name} cannot be from a disposable email provider.";
    }
}