using Microsoft.AspNetCore.Authorization;

namespace Shared.Authentication.Authorization;

/// <summary>
/// Attribute to require authentication for controllers or actions
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public class RequireAuthenticationAttribute : AuthorizeAttribute
{
    public RequireAuthenticationAttribute()
    {
        AuthenticationSchemes = "Bearer";
    }
}

/// <summary>
/// Attribute to require specific roles for controllers or actions
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public class RequireRoleAttribute : AuthorizeAttribute
{
    public RequireRoleAttribute(params string[] roles)
    {
        Roles = string.Join(",", roles);
        AuthenticationSchemes = "Bearer";
    }
}

/// <summary>
/// Common role names used in the application
/// </summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
    public const string Customer = "Customer";
    public const string Manager = "Manager";
}