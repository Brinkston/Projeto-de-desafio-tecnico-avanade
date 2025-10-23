using Microsoft.EntityFrameworkCore;
using Shared.Models.Entities;
using System.Security.Cryptography;
using System.Text;

namespace AuthService.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AuthDbContext context, ILogger logger)
    {
        try
        {
            // Check if database has been seeded
            if (await context.Users.AnyAsync())
            {
                logger.LogInformation("Database already contains data. Skipping seeding.");
                return;
            }

            logger.LogInformation("Seeding auth database with initial data...");

            var users = new List<User>
            {
                new User
                {
                    Username = "admin",
                    Email = "admin@ecommerce.com",
                    PasswordHash = HashPassword("Admin123!"),
                    Roles = new List<string> { "Admin", "User" },
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    Username = "customer1",
                    Email = "customer1@example.com",
                    PasswordHash = HashPassword("Customer123!"),
                    Roles = new List<string> { "User" },
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    Username = "customer2",
                    Email = "customer2@example.com",
                    PasswordHash = HashPassword("Customer123!"),
                    Roles = new List<string> { "User" },
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    Username = "customer3",
                    Email = "customer3@example.com",
                    PasswordHash = HashPassword("Customer123!"),
                    Roles = new List<string> { "User" },
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    Username = "manager",
                    Email = "manager@ecommerce.com",
                    PasswordHash = HashPassword("Manager123!"),
                    Roles = new List<string> { "Manager", "User" },
                    CreatedAt = DateTime.UtcNow
                }
            };

            await context.Users.AddRangeAsync(users);
            await context.SaveChangesAsync();

            logger.LogInformation("Successfully seeded {Count} users into the auth database.", users.Count);
            logger.LogInformation("Default users created:");
            logger.LogInformation("- Admin: admin@ecommerce.com / Admin123!");
            logger.LogInformation("- Manager: manager@ecommerce.com / Manager123!");
            logger.LogInformation("- Customers: customer1@example.com, customer2@example.com, customer3@example.com / Customer123!");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the auth database.");
            throw;
        }
    }

    private static string HashPassword(string password)
    {
        // Simple password hashing for demo purposes
        // In production, use BCrypt or similar
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password + "salt"));
        return Convert.ToBase64String(hashedBytes);
    }
}