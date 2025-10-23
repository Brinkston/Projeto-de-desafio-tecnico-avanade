using EndToEnd.Tests.Helpers;
using EndToEnd.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Xunit;
using InventoryService.Data;
using SalesService.Data;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace EndToEnd.Tests.Integration;

/// <summary>
/// End-to-end integration tests for complete order flow
/// Tests Requirements: 2.1, 2.5, 3.1, 3.2
/// </summary>
public class CompleteOrderFlowTests : IClassFixture<TestContainerSetup>, IAsyncLifetime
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

    public CompleteOrderFlowTests(TestContainerSetup containerSetup)
    {
        _containerSetup = containerSetup;
    }

    public async Task InitializeAsync()
    {
        // Create test factories for each service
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
    public async Task CompleteOrderFlow_Should_Create_Order_And_Reduce_Stock()
    {
        // Arrange - Get authentication token
        var loginRequest = new { username = "testuser", password = "testpass123" };
        var loginContent = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");
        
        var loginResponse = await _authClient.PostAsync("/api/auth/login", loginContent);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        
        var loginResult = JsonSerializer.Deserialize<JsonElement>(await loginResponse.Content.ReadAsStringAsync());
        var token = loginResult.GetProperty("token").GetString();
        Assert.NotNull(token);

        // Set authorization header
        _salesClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        _inventoryClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Get initial stock quantity
        var initialStockResponse = await _inventoryClient.GetAsync($"/api/products/{TestDataHelper.TestProducts.Product1Id}");
        Assert.Equal(HttpStatusCode.OK, initialStockResponse.StatusCode);
        
        var initialProduct = JsonSerializer.Deserialize<JsonElement>(await initialStockResponse.Content.ReadAsStringAsync());
        var initialStock = initialProduct.GetProperty("stockQuantity").GetInt32();

        // Act - Create order
        var orderRequest = new
        {
            customerId = TestDataHelper.TestUsers.TestUserId,
            items = new[]
            {
                new { productId = TestDataHelper.TestProducts.Product1Id, quantity = 5, unitPrice = 10.99 }
            }
        };

        var orderContent = new StringContent(JsonSerializer.Serialize(orderRequest), Encoding.UTF8, "application/json");
        var orderResponse = await _salesClient.PostAsync("/api/orders", orderContent);

        // Assert - Order creation
        Assert.Equal(HttpStatusCode.Created, orderResponse.StatusCode);
        
        var orderResult = JsonSerializer.Deserialize<JsonElement>(await orderResponse.Content.ReadAsStringAsync());
        var orderId = orderResult.GetProperty("id").GetInt32();
        var totalAmount = orderResult.GetProperty("totalAmount").GetDecimal();
        
        Assert.True(orderId > 0);
        Assert.Equal(54.95m, totalAmount); // 5 * 10.99

        // Wait for message processing
        await Task.Delay(3000);

        // Assert - Stock reduction
        var updatedStockResponse = await _inventoryClient.GetAsync($"/api/products/{TestDataHelper.TestProducts.Product1Id}");
        Assert.Equal(HttpStatusCode.OK, updatedStockResponse.StatusCode);
        
        var updatedProduct = JsonSerializer.Deserialize<JsonElement>(await updatedStockResponse.Content.ReadAsStringAsync());
        var updatedStock = updatedProduct.GetProperty("stockQuantity").GetInt32();
        
        Assert.Equal(initialStock - 5, updatedStock);

        // Verify order can be retrieved
        var getOrderResponse = await _salesClient.GetAsync($"/api/orders/{orderId}");
        Assert.Equal(HttpStatusCode.OK, getOrderResponse.StatusCode);
        
        var retrievedOrder = JsonSerializer.Deserialize<JsonElement>(await getOrderResponse.Content.ReadAsStringAsync());
        Assert.Equal(orderId, retrievedOrder.GetProperty("id").GetInt32());
        Assert.Equal(TestDataHelper.TestUsers.TestUserId, retrievedOrder.GetProperty("customerId").GetString());
    }

    [Fact]
    public async Task OrderFlow_Should_Reject_Order_With_Insufficient_Stock()
    {
        // Arrange - Get authentication token
        var loginRequest = new { username = "testuser", password = "testpass123" };
        var loginContent = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");
        
        var loginResponse = await _authClient.PostAsync("/api/auth/login", loginContent);
        var loginResult = JsonSerializer.Deserialize<JsonElement>(await loginResponse.Content.ReadAsStringAsync());
        var token = loginResult.GetProperty("token").GetString();

        _salesClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        _inventoryClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Get initial stock for low stock product
        var initialStockResponse = await _inventoryClient.GetAsync($"/api/products/{TestDataHelper.TestProducts.LowStockProductId}");
        var initialProduct = JsonSerializer.Deserialize<JsonElement>(await initialStockResponse.Content.ReadAsStringAsync());
        var initialStock = initialProduct.GetProperty("stockQuantity").GetInt32();

        // Act - Try to order more than available stock
        var orderRequest = new
        {
            customerId = TestDataHelper.TestUsers.TestUserId,
            items = new[]
            {
                new { productId = TestDataHelper.TestProducts.LowStockProductId, quantity = initialStock + 10, unitPrice = 15.00 }
            }
        };

        var orderContent = new StringContent(JsonSerializer.Serialize(orderRequest), Encoding.UTF8, "application/json");
        var orderResponse = await _salesClient.PostAsync("/api/orders", orderContent);

        // Assert - Order should be rejected
        Assert.Equal(HttpStatusCode.BadRequest, orderResponse.StatusCode);
        
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(await orderResponse.Content.ReadAsStringAsync());
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        Assert.Contains("insufficient stock", error.GetProperty("message").GetString().ToLower());

        // Verify stock was not reduced
        var finalStockResponse = await _inventoryClient.GetAsync($"/api/products/{TestDataHelper.TestProducts.LowStockProductId}");
        var finalProduct = JsonSerializer.Deserialize<JsonElement>(await finalStockResponse.Content.ReadAsStringAsync());
        var finalStock = finalProduct.GetProperty("stockQuantity").GetInt32();
        
        Assert.Equal(initialStock, finalStock);
    }

    [Fact]
    public async Task OrderFlow_Should_Handle_Out_Of_Stock_Product()
    {
        // Arrange - Get authentication token
        var loginRequest = new { username = "testuser", password = "testpass123" };
        var loginContent = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");
        
        var loginResponse = await _authClient.PostAsync("/api/auth/login", loginContent);
        var loginResult = JsonSerializer.Deserialize<JsonElement>(await loginResponse.Content.ReadAsStringAsync());
        var token = loginResult.GetProperty("token").GetString();

        _salesClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act - Try to order out of stock product
        var orderRequest = new
        {
            customerId = TestDataHelper.TestUsers.TestUserId,
            items = new[]
            {
                new { productId = TestDataHelper.TestProducts.OutOfStockProductId, quantity = 1, unitPrice = 30.00 }
            }
        };

        var orderContent = new StringContent(JsonSerializer.Serialize(orderRequest), Encoding.UTF8, "application/json");
        var orderResponse = await _salesClient.PostAsync("/api/orders", orderContent);

        // Assert - Order should be rejected
        Assert.Equal(HttpStatusCode.BadRequest, orderResponse.StatusCode);
        
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(await orderResponse.Content.ReadAsStringAsync());
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        Assert.Contains("out of stock", error.GetProperty("message").GetString().ToLower());
    }

    [Fact]
    public async Task OrderFlow_Should_Handle_Multiple_Items_Order()
    {
        // Arrange - Get authentication token
        var loginRequest = new { username = "testuser", password = "testpass123" };
        var loginContent = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");
        
        var loginResponse = await _authClient.PostAsync("/api/auth/login", loginContent);
        var loginResult = JsonSerializer.Deserialize<JsonElement>(await loginResponse.Content.ReadAsStringAsync());
        var token = loginResult.GetProperty("token").GetString();

        _salesClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        _inventoryClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Get initial stock quantities
        var product1Response = await _inventoryClient.GetAsync($"/api/products/{TestDataHelper.TestProducts.Product1Id}");
        var product1 = JsonSerializer.Deserialize<JsonElement>(await product1Response.Content.ReadAsStringAsync());
        var initialStock1 = product1.GetProperty("stockQuantity").GetInt32();

        var product2Response = await _inventoryClient.GetAsync($"/api/products/{TestDataHelper.TestProducts.Product2Id}");
        var product2 = JsonSerializer.Deserialize<JsonElement>(await product2Response.Content.ReadAsStringAsync());
        var initialStock2 = product2.GetProperty("stockQuantity").GetInt32();

        // Act - Create order with multiple items
        var orderRequest = new
        {
            customerId = TestDataHelper.TestUsers.TestUserId,
            items = new[]
            {
                new { productId = TestDataHelper.TestProducts.Product1Id, quantity = 3, unitPrice = 10.99 },
                new { productId = TestDataHelper.TestProducts.Product2Id, quantity = 2, unitPrice = 25.50 }
            }
        };

        var orderContent = new StringContent(JsonSerializer.Serialize(orderRequest), Encoding.UTF8, "application/json");
        var orderResponse = await _salesClient.PostAsync("/api/orders", orderContent);

        // Assert - Order creation
        Assert.Equal(HttpStatusCode.Created, orderResponse.StatusCode);
        
        var orderResult = JsonSerializer.Deserialize<JsonElement>(await orderResponse.Content.ReadAsStringAsync());
        var totalAmount = orderResult.GetProperty("totalAmount").GetDecimal();
        
        Assert.Equal(83.97m, totalAmount); // (3 * 10.99) + (2 * 25.50)

        // Wait for message processing
        await Task.Delay(3000);

        // Assert - Both products' stock reduced
        var updatedProduct1Response = await _inventoryClient.GetAsync($"/api/products/{TestDataHelper.TestProducts.Product1Id}");
        var updatedProduct1 = JsonSerializer.Deserialize<JsonElement>(await updatedProduct1Response.Content.ReadAsStringAsync());
        var updatedStock1 = updatedProduct1.GetProperty("stockQuantity").GetInt32();
        
        var updatedProduct2Response = await _inventoryClient.GetAsync($"/api/products/{TestDataHelper.TestProducts.Product2Id}");
        var updatedProduct2 = JsonSerializer.Deserialize<JsonElement>(await updatedProduct2Response.Content.ReadAsStringAsync());
        var updatedStock2 = updatedProduct2.GetProperty("stockQuantity").GetInt32();
        
        Assert.Equal(initialStock1 - 3, updatedStock1);
        Assert.Equal(initialStock2 - 2, updatedStock2);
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