using Microsoft.EntityFrameworkCore;
using SalesService.Models;

namespace SalesService.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(SalesDbContext context, ILogger logger)
    {
        try
        {
            // Check if database has been seeded
            if (await context.Orders.AnyAsync())
            {
                logger.LogInformation("Database already contains data. Skipping seeding.");
                return;
            }

            logger.LogInformation("Seeding sales database with initial data...");

            // Create sample orders for demonstration
            var sampleOrders = new List<Order>
            {
                new Order
                {
                    CustomerId = "customer1@example.com",
                    OrderDate = DateTime.UtcNow.AddDays(-7),
                    Status = OrderStatus.Delivered,
                    TotalAmount = 1329.98m,
                    Items = new List<OrderItem>
                    {
                        new OrderItem
                        {
                            ProductId = 1, // Laptop Computer
                            Quantity = 1,
                            UnitPrice = 1299.99m
                        },
                        new OrderItem
                        {
                            ProductId = 2, // Wireless Mouse
                            Quantity = 1,
                            UnitPrice = 29.99m
                        }
                    }
                },
                new Order
                {
                    CustomerId = "customer2@example.com",
                    OrderDate = DateTime.UtcNow.AddDays(-5),
                    Status = OrderStatus.Shipped,
                    TotalAmount = 289.97m,
                    Items = new List<OrderItem>
                    {
                        new OrderItem
                        {
                            ProductId = 3, // Mechanical Keyboard
                            Quantity = 1,
                            UnitPrice = 89.99m
                        },
                        new OrderItem
                        {
                            ProductId = 5, // Wireless Headphones
                            Quantity = 1,
                            UnitPrice = 199.99m
                        }
                    }
                },
                new Order
                {
                    CustomerId = "customer3@example.com",
                    OrderDate = DateTime.UtcNow.AddDays(-2),
                    Status = OrderStatus.Processing,
                    TotalAmount = 749.98m,
                    Items = new List<OrderItem>
                    {
                        new OrderItem
                        {
                            ProductId = 6, // Smartphone
                            Quantity = 1,
                            UnitPrice = 699.99m
                        },
                        new OrderItem
                        {
                            ProductId = 4, // USB-C Hub
                            Quantity = 1,
                            UnitPrice = 49.99m
                        }
                    }
                }
            };

            await context.Orders.AddRangeAsync(sampleOrders);
            await context.SaveChangesAsync();

            logger.LogInformation("Successfully seeded {Count} orders into the sales database.", sampleOrders.Count);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the sales database.");
            throw;
        }
    }
}