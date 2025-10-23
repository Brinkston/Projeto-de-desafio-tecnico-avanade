using System.ComponentModel.DataAnnotations;

namespace Shared.Models.Validation;

/// <summary>
/// Validates that a decimal value is positive (greater than 0)
/// </summary>
public class PositiveDecimalAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is decimal decimalValue)
        {
            return decimalValue > 0;
        }
        return false;
    }

    public override string FormatErrorMessage(string name)
    {
        return $"{name} must be a positive value greater than 0.";
    }
}

/// <summary>
/// Validates that an integer value is non-negative (greater than or equal to 0)
/// </summary>
public class NonNegativeIntegerAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is int intValue)
        {
            return intValue >= 0;
        }
        return false;
    }

    public override string FormatErrorMessage(string name)
    {
        return $"{name} cannot be negative.";
    }
}

/// <summary>
/// Validates that a string is not null, empty, or whitespace
/// </summary>
public class NotEmptyStringAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is string stringValue)
        {
            return !string.IsNullOrWhiteSpace(stringValue);
        }
        return false;
    }

    public override string FormatErrorMessage(string name)
    {
        return $"{name} cannot be empty or whitespace.";
    }
}

/// <summary>
/// Validates that a collection has at least one item
/// </summary>
public class NotEmptyCollectionAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is System.Collections.ICollection collection)
        {
            return collection.Count > 0;
        }
        return false;
    }

    public override string FormatErrorMessage(string name)
    {
        return $"{name} must contain at least one item.";
    }
}