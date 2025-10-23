using Microsoft.EntityFrameworkCore;
using Shared.Models.Entities;

namespace InventoryService.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(InventoryDbContext context, ILogger logger)
    {
        try
        {
            // Check if database has been seeded
            if (await context.Products.AnyAsync())
            {
                logger.LogInformation("Database already contains data. Skipping seeding.");
                return;
            }

            logger.LogInformation("Seeding inventory database with initial data...");

            var products = new List<Product>
            {
                new Product
                {
                    Name = "Laptop Computer",
                    Description = "High-performance laptop with 16GB RAM and 512GB SSD",
                    Price = 1299.99m,
                    StockQuantity = 50,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product
                {
                    Name = "Wireless Mouse",
                    Description = "Ergonomic wireless mouse with precision tracking",
                    Price = 29.99m,
                    StockQuantity = 200,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product
                {
                    Name = "Mechanical Keyboard",
                    Description = "RGB backlit mechanical keyboard with blue switches",
                    Price = 89.99m,
                    StockQuantity = 75,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product
                {
                    Name = "USB-C Hub",
                    Description = "Multi-port USB-C hub with HDMI, USB 3.0, and power delivery",
                    Price = 49.99m,
                    StockQuantity = 120,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product
                {
                    Name = "Wireless Headphones",
                    Description = "Noise-cancelling wireless headphones with 30-hour battery",
                    Price = 199.99m,
                    StockQuantity = 80,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product
                {
                    Name = "Smartphone",
                    Description = "Latest smartphone with 128GB storage and dual camera",
                    Price = 699.99m,
                    StockQuantity = 30,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product
                {
                    Name = "Tablet",
                    Description = "10-inch tablet with stylus support and 256GB storage",
                    Price = 399.99m,
                    StockQuantity = 40,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product
                {
                    Name = "Monitor",
                    Description = "27-inch 4K monitor with USB-C connectivity",
                    Price = 349.99m,
                    StockQuantity = 25,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            };

            await context.Products.AddRangeAsync(products);
            await context.SaveChangesAsync();

            logger.LogInformation("Successfully seeded {Count} products into the inventory database.", products.Count);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the inventory database.");
            throw;
        }
    }
}