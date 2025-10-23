using Xunit;
using System.ComponentModel.DataAnnotations;
using SalesService.Models;
using SalesService.DTOs;

namespace SalesService.Tests.Models;

public class OrderValidationTests
{
    [Fact]
    public void Order_ValidData_PassesValidation()
    {
        // Arrange
        var order = new Order
        {
            CustomerId = "customer123",
            TotalAmount = 29.99m,
            Items = new List<OrderItem>
            {
                new() { ProductId = 1, Quantity = 2, UnitPrice = 14.99m }
            }
        };

        // Act
        var validationResults = ValidateModel(order);

        // Assert
        Assert.Empty(validationResults);
    }

    [Fact]
    public void Order_EmptyCustomerId_FailsValidation()
    {
        // Arrange
        var order = new Order
        {
            CustomerId = "",
            TotalAmount = 29.99m
        };

        // Act
        var validationResults = ValidateModel(order);

        // Assert
        Assert.Single(validationResults);
        Assert.Contains("Customer ID is required", validationResults[0].ErrorMessage);
    }

    [Fact]
    public void Order_ZeroTotalAmount_FailsValidation()
    {
        // Arrange
        var order = new Order
        {
            CustomerId = "customer123",
            TotalAmount = 0m
        };

        // Act
        var validationResults = ValidateModel(order);

        // Assert
        Assert.Single(validationResults);
        Assert.Contains("Total amount must be greater than 0", validationResults[0].ErrorMessage);
    }

    [Fact]
    public void Order_NegativeTotalAmount_FailsValidation()
    {
        // Arrange
        var order = new Order
        {
            CustomerId = "customer123",
            TotalAmount = -10.99m
        };

        // Act
        var validationResults = ValidateModel(order);

        // Assert
        Assert.Single(validationResults);
        Assert.Contains("Total amount must be greater than 0", validationResults[0].ErrorMessage);
    }

    [Fact]
    public void OrderItem_ValidData_PassesValidation()
    {
        // Arrange
        var orderItem = new OrderItem
        {
            ProductId = 1,
            Quantity = 2,
            UnitPrice = 14.99m
        };

        // Act
        var validationResults = ValidateModel(orderItem);

        // Assert
        Assert.Empty(validationResults);
    }

    [Fact]
    public void OrderItem_ZeroQuantity_FailsValidation()
    {
        // Arrange
        var orderItem = new OrderItem
        {
            ProductId = 1,
            Quantity = 0,
            UnitPrice = 14.99m
        };

        // Act
        var validationResults = ValidateModel(orderItem);

        // Assert
        Assert.Single(validationResults);
        Assert.Contains("Quantity must be at least 1", validationResults[0].ErrorMessage);
    }

    [Fact]
    public void OrderItem_NegativeQuantity_FailsValidation()
    {
        // Arrange
        var orderItem = new OrderItem
        {
            ProductId = 1,
            Quantity = -1,
            UnitPrice = 14.99m
        };

        // Act
        var validationResults = ValidateModel(orderItem);

        // Assert
        Assert.Single(validationResults);
        Assert.Contains("Quantity must be at least 1", validationResults[0].ErrorMessage);
    }

    [Fact]
    public void OrderItem_ZeroUnitPrice_FailsValidation()
    {
        // Arrange
        var orderItem = new OrderItem
        {
            ProductId = 1,
            Quantity = 2,
            UnitPrice = 0m
        };

        // Act
        var validationResults = ValidateModel(orderItem);

        // Assert
        Assert.Single(validationResults);
        Assert.Contains("Unit price must be greater than 0", validationResults[0].ErrorMessage);
    }

    [Fact]
    public void CreateOrderRequest_ValidData_PassesValidation()
    {
        // Arrange
        var request = new CreateOrderRequest
        {
            CustomerId = "customer123",
            Items = new List<CreateOrderItemRequest>
            {
                new() { ProductId = 1, Quantity = 2 }
            }
        };

        // Act
        var validationResults = ValidateModel(request);

        // Assert
        Assert.Empty(validationResults);
    }

    [Fact]
    public void CreateOrderRequest_EmptyCustomerId_FailsValidation()
    {
        // Arrange
        var request = new CreateOrderRequest
        {
            CustomerId = "",
            Items = new List<CreateOrderItemRequest>
            {
                new() { ProductId = 1, Quantity = 2 }
            }
        };

        // Act
        var validationResults = ValidateModel(request);

        // Assert
        Assert.Single(validationResults);
        Assert.Contains("Customer ID is required", validationResults[0].ErrorMessage);
    }

    [Fact]
    public void CreateOrderRequest_EmptyItems_FailsValidation()
    {
        // Arrange
        var request = new CreateOrderRequest
        {
            CustomerId = "customer123",
            Items = new List<CreateOrderItemRequest>()
        };

        // Act
        var validationResults = ValidateModel(request);

        // Assert
        Assert.Single(validationResults);
        Assert.Contains("At least one order item is required", validationResults[0].ErrorMessage);
    }

    [Fact]
    public void CreateOrderItemRequest_ValidData_PassesValidation()
    {
        // Arrange
        var request = new CreateOrderItemRequest
        {
            ProductId = 1,
            Quantity = 2
        };

        // Act
        var validationResults = ValidateModel(request);

        // Assert
        Assert.Empty(validationResults);
    }

    [Fact]
    public void CreateOrderItemRequest_ZeroProductId_FailsValidation()
    {
        // Arrange
        var request = new CreateOrderItemRequest
        {
            ProductId = 0,
            Quantity = 2
        };

        // Act
        var validationResults = ValidateModel(request);

        // Assert
        Assert.Single(validationResults);
        Assert.Contains("Product ID must be greater than 0", validationResults[0].ErrorMessage);
    }

    [Fact]
    public void CreateOrderItemRequest_ZeroQuantity_FailsValidation()
    {
        // Arrange
        var request = new CreateOrderItemRequest
        {
            ProductId = 1,
            Quantity = 0
        };

        // Act
        var validationResults = ValidateModel(request);

        // Assert
        Assert.Single(validationResults);
        Assert.Contains("Quantity must be at least 1", validationResults[0].ErrorMessage);
    }

    [Fact]
    public void OrderItemDto_TotalPrice_CalculatesCorrectly()
    {
        // Arrange
        var orderItemDto = new OrderItemDto
        {
            Id = 1,
            ProductId = 1,
            Quantity = 3,
            UnitPrice = 15.99m
        };

        // Act
        var totalPrice = orderItemDto.TotalPrice;

        // Assert
        Assert.Equal(47.97m, totalPrice);
    }

    private static List<ValidationResult> ValidateModel(object model)
    {
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        Validator.TryValidateObject(model, validationContext, validationResults, true);
        return validationResults;
    }
}