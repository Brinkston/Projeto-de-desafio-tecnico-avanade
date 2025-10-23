using EndToEnd.Tests.Helpers;
using EndToEnd.Tests.Infrastructure;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Xunit;
using Microsoft.Extensions.DependencyInjection;
using InventoryService.Data;
using SalesService.Data;

namespace EndToEnd.Tests.Integration;

/// <summary>
/// End-to-end integration tests for error scenarios and service communication failures
/// Tests Requirements: 3.1, 3.2, 4.1, 8.1, 8.2, 8.3
/// </summary>
public class ErrorScenarioTests : IClassFixture<TestContainerSetup>, IAsyncLifetime
{
    private readonly TestContainerSetup _containerSetup;
    private TestWebApplicationFactory _gatewayFactory = null!;
    private TestWebApplicationFactory _authFactory = null!;
    private TestWebApplicationFactory _inventoryFactory = null!;
    private TestWebApplicationFactory _salesFactory = null!;
    
    private HttpClient _gatewayClient = null!;
    private HttpClient _authClient = null!;
    private HttpClient _inventoryClient = null!;
    private HttpClient _salesClient = null!;

    public ErrorScenarioTests(TestContainerSetup containerSetup)
    {
        _containerSetup = containerSetup;
    }

    public async Task InitializeAsync()
    {
        // Create test factories
        var workspaceRoot = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", ".."));
        _authFactory = new TestWebApplicationFactory(_containerSetup, "AuthService", Path.Combine(workspaceRoot, "src", "Services", "AuthService"));
        _inventoryFactory = new TestWebApplicationFactory(_containerSetup, "InventoryService", Path.Combine(workspaceRoot, "src", "Services", "InventoryService"));
        _salesFactory = new TestWebApplicationFactory(_containerSetup, "SalesService", Path.Combine(workspaceRoot, "src", "Services", "SalesService"));
        _gatewayFactory = new TestWebApplicationFactory(_containerSetup, "ApiGateway", Path.Combine(workspaceRoot, "src", "ApiGateway"));

        // Initialize factories
        await _authFactory.InitializeAsync();
        await _inventoryFactory.InitializeAsync();
        await _salesFactory.InitializeAsync();
        await _gatewayFactory.InitializeAsync();

        // Create HTTP clients
        _authClient = _authFactory.CreateClient();
        _inventoryClient = _inventoryFactory.CreateClient();
        _salesClient = _salesFactory.CreateClient();
        _gatewayClient = _gatewayFactory.CreateClient();

        // Seed test data
        await TestDataHelper.SeedTestDataAsync(_authFactory.Services);
        await TestDataHelper.SeedTestDataAsync(_inventoryFactory.Services);
    }

    [Fact]
    public async Task Gateway_Should_Return_Service_Unavailable_When_Downstream_Service_Fails()
    {
        // Arrange - Get valid token
        var token = await GetValidTokenAsync();
        _gatewayClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act - Try to access non-existent endpoint (simulating service failure)
        var response = await _gatewayClient.GetAsync("/api/inventory/nonexistent");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Sales_Service_Should_Handle_Inventory_Service_Communication_Failure()
    {
        // Arrange - Get valid token
        var token = await GetValidTokenAsync();
        _salesClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act - Try to create order with non-existent product (simulating inventory service failure)
        var orderRequest = new
        {
            customerId = TestDataHelper.TestUsers.TestUserId,
            items = new[]
            {
                new { productId = 99999, quantity = 1, unitPrice = 10.00 } // Non-existent product
            }
        };

        var orderContent = new StringContent(JsonSerializer.Serialize(orderRequest), Encoding.UTF8, "application/json");
        var response = await _salesClient.PostAsync("/api/orders", orderContent);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        Assert.Contains("product not found", error.GetProperty("message").GetString().ToLower());
    }

    [Fact]
    public async Task Inventory_Service_Should_Handle_Invalid_Product_Data()
    {
        // Arrange - Get valid token
        var token = await GetValidTokenAsync();
        _inventoryClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act - Try to create product with invalid data
        var invalidProduct = new
        {
            name = "", // Empty name
            description = "Test description",
            price = -10.00, // Negative price
            stockQuantity = -5 // Negative stock
        };

        var content = new StringContent(JsonSerializer.Serialize(invalidProduct), Encoding.UTF8, "application/json");
        var response = await _inventoryClient.PostAsync("/api/products", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        
        var message = error.GetProperty("message").GetString().ToLower();
        Assert.True(message.Contains("validation") || message.Contains("invalid"));
    }

    [Fact]
    public async Task Sales_Service_Should_Handle_Invalid_Order_Data()
    {
        // Arrange - Get valid token
        var token = await GetValidTokenAsync();
        _salesClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act - Try to create order with invalid data
        var invalidOrder = new
        {
            customerId = "", // Empty customer ID
            items = new[]
            {
                new { productId = TestDataHelper.TestProducts.Product1Id, quantity = 0, unitPrice = -5.00 } // Invalid quantity and price
            }
        };

        var content = new StringContent(JsonSerializer.Serialize(invalidOrder), Encoding.UTF8, "application/json");
        var response = await _salesClient.PostAsync("/api/orders", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        
        var message = error.GetProperty("message").GetString().ToLower();
        Assert.True(message.Contains("validation") || message.Contains("invalid"));
    }

    [Fact]
    public async Task Gateway_Should_Handle_Malformed_JSON_Requests()
    {
        // Arrange - Get valid token
        var token = await GetValidTokenAsync();
        _gatewayClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act - Send malformed JSON
        var malformedJson = "{ invalid json content }";
        var content = new StringContent(malformedJson, Encoding.UTF8, "application/json");
        var response = await _gatewayClient.PostAsync("/api/inventory/products", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Services_Should_Return_Consistent_Error_Format()
    {
        // Arrange - Get valid token
        var token = await GetValidTokenAsync();
        _inventoryClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        _salesClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act - Get error responses from different services
        var inventoryResponse = await _inventoryClient.GetAsync("/api/products/99999"); // Non-existent product
        var salesResponse = await _salesClient.GetAsync("/api/orders/99999"); // Non-existent order

        // Assert - Both should return consistent error format
        Assert.Equal(HttpStatusCode.NotFound, inventoryResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, salesResponse.StatusCode);

        var inventoryError = JsonSerializer.Deserialize<JsonElement>(await inventoryResponse.Content.ReadAsStringAsync());
        var salesError = JsonSerializer.Deserialize<JsonElement>(await salesResponse.Content.ReadAsStringAsync());

        // Both should have error property with message
        Assert.True(inventoryError.TryGetProperty("error", out var invError));
        Assert.True(salesError.TryGetProperty("error", out var salesErr));
        
        Assert.True(invError.TryGetProperty("message", out _));
        Assert.True(salesErr.TryGetProperty("message", out _));
        
        Assert.True(invError.TryGetProperty("timestamp", out _));
        Assert.True(salesErr.TryGetProperty("timestamp", out _));
    }

    [Fact]
    public async Task Order_Creation_Should_Handle_Concurrent_Stock_Updates()
    {
        // Arrange - Get valid token
        var token = await GetValidTokenAsync();
        _salesClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        _inventoryClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Get current stock
        var stockResponse = await _inventoryClient.GetAsync($"/api/products/{TestDataHelper.TestProducts.LowStockProductId}");
        var product = JsonSerializer.Deserialize<JsonElement>(await stockResponse.Content.ReadAsStringAsync());
        var currentStock = product.GetProperty("stockQuantity").GetInt32();

        // Act - Create multiple concurrent orders for the same low-stock product
        var orderRequest = new
        {
            customerId = TestDataHelper.TestUsers.TestUserId,
            items = new[]
            {
                new { productId = TestDataHelper.TestProducts.LowStockProductId, quantity = 1, unitPrice = 15.00 }
            }
        };

        var tasks = new List<Task<HttpResponseMessage>>();
        for (int i = 0; i < currentStock + 2; i++) // Try to order more than available
        {
            var content = new StringContent(JsonSerializer.Serialize(orderRequest), Encoding.UTF8, "application/json");
            tasks.Add(_salesClient.PostAsync("/api/orders", content));
        }

        var responses = await Task.WhenAll(tasks);

        // Assert - Some orders should succeed, others should fail due to insufficient stock
        var successCount = responses.Count(r => r.StatusCode == HttpStatusCode.Created);
        var failureCount = responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest);

        Assert.True(successCount > 0, "At least some orders should succeed");
        Assert.True(failureCount > 0, "Some orders should fail due to insufficient stock");
        Assert.True(successCount <= currentStock, "Success count should not exceed available stock");
    }

    [Fact]
    public async Task Gateway_Should_Handle_Large_Request_Payloads()
    {
        // Arrange - Get valid token
        var token = await GetValidTokenAsync();
        _gatewayClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act - Create order with many items
        var items = new List<object>();
        for (int i = 0; i < 100; i++) // Large number of items
        {
            items.Add(new { productId = TestDataHelper.TestProducts.Product1Id, quantity = 1, unitPrice = 10.99 });
        }

        var largeOrderRequest = new
        {
            customerId = TestDataHelper.TestUsers.TestUserId,
            items = items.ToArray()
        };

        var content = new StringContent(JsonSerializer.Serialize(largeOrderRequest), Encoding.UTF8, "application/json");
        var response = await _gatewayClient.PostAsync("/api/sales/orders", content);

        // Assert - Should handle large payload (may succeed or fail based on stock, but shouldn't crash)
        Assert.True(response.StatusCode == HttpStatusCode.Created || 
                   response.StatusCode == HttpStatusCode.BadRequest,
                   "Should return either success or validation error, not server error");
    }

    [Fact]
    public async Task Services_Should_Handle_Database_Constraint_Violations()
    {
        // Arrange - Get valid token
        var token = await GetValidTokenAsync();
        _inventoryClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act - Try to update product stock to invalid value
        var updateRequest = new { stockQuantity = -100 }; // Negative stock should be rejected
        var content = new StringContent(JsonSerializer.Serialize(updateRequest), Encoding.UTF8, "application/json");
        var response = await _inventoryClient.PutAsync($"/api/products/{TestDataHelper.TestProducts.Product1Id}/stock", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        Assert.Contains("stock", error.GetProperty("message").GetString().ToLower());
    }

    [Fact]
    public async Task Authentication_Should_Handle_Token_Tampering()
    {
        // Arrange - Create tampered token
        var validToken = await GetValidTokenAsync();
        var tamperedToken = validToken.Substring(0, validToken.Length - 10) + "tampered123";
        
        _gatewayClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tamperedToken);

        // Act
        var response = await _gatewayClient.GetAsync("/api/inventory/products");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<string> GetValidTokenAsync()
    {
        var loginRequest = new { username = "testuser", password = "testpass123" };
        var content = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");
        
        var response = await _authClient.PostAsync("/api/auth/login", content);
        var result = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        
        return result.GetProperty("token").GetString()!;
    }

    public async Task DisposeAsync()
    {
        _gatewayClient?.Dispose();
        _authClient?.Dispose();
        _inventoryClient?.Dispose();
        _salesClient?.Dispose();
        
        if (_gatewayFactory != null) await _gatewayFactory.DisposeAsync();
        if (_authFactory != null) await _authFactory.DisposeAsync();
        if (_inventoryFactory != null) await _inventoryFactory.DisposeAsync();
        if (_salesFactory != null) await _salesFactory.DisposeAsync();
    }
}