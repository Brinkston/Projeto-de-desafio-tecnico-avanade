using InventoryService.Data;
using Shared.Models.Entities;
using SalesService.Data;
using AuthService.Data;
using Microsoft.Extensions.DependencyInjection;
using BCrypt.Net;

namespace EndToEnd.Tests.Helpers;

/// <summary>
/// Helper class for setting up test data
/// </summary>
public static class TestDataHelper
{
    public static async Task SeedTestDataAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        
        await SeedInventoryDataAsync(scope.ServiceProvider);
        await SeedAuthDataAsync(scope.ServiceProvider);
    }

    private static async Task SeedInventoryDataAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetService<InventoryDbContext>();
        if (context == null) return;

        // Clear existing data
        context.Products.RemoveRange(context.Products);
        await context.SaveChangesAsync();

        // Add test products
        var products = new[]
        {
            new Product
            {
                Name = "Test Product 1",
                Description = "Description for test product 1",
                Price = 10.99m,
                StockQuantity = 100
            },
            new Product
            {
                Name = "Test Product 2",
                Description = "Description for test product 2",
                Price = 25.50m,
                StockQuantity = 50
            },
            new Product
            {
                Name = "Low Stock Product",
                Description = "Product with low stock for testing",
                Price = 15.00m,
                StockQuantity = 2
            },
            new Product
            {
                Name = "Out of Stock Product",
                Description = "Product with no stock for testing",
                Price = 30.00m,
                StockQuantity = 0
            }
        };

        context.Products.AddRange(products);
        await context.SaveChangesAsync();
    }

    private static async Task SeedAuthDataAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetService<AuthDbContext>();
        if (context == null) return;

        // Clear existing data
        context.Users.RemoveRange(context.Users);
        await context.SaveChangesAsync();

        // Add test users
        var users = new[]
        {
            new User
            {
                Username = "testuser",
                Email = "test@example.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("testpass123"),
                Roles = new List<string> { "Customer" }
            },
            new User
            {
                Username = "adminuser",
                Email = "admin@example.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("adminpass123"),
                Roles = new List<string> { "Admin" }
            }
        };

        context.Users.AddRange(users);
        await context.SaveChangesAsync();
    }

    public static class TestProducts
    {
        public const int Product1Id = 1;
        public const int Product2Id = 2;
        public const int LowStockProductId = 3;
        public const int OutOfStockProductId = 4;
    }

    public static class TestUsers
    {
        public const string TestUserId = "test-user-123";
        public const string TestUserEmail = "test@example.com";
        public const string AdminUserId = "admin-user-123";
        public const string AdminUserEmail = "admin@example.com";
    }
}