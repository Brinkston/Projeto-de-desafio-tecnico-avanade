using ApiGateway.Tests.Helpers;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace ApiGateway.Tests.Integration;

/// <summary>
/// Integration tests for API Gateway routing functionality
/// Tests Requirements: 4.1, 4.2, 4.4
/// </summary>
public class GatewayRoutingTests : IClassFixture<TestWebApplicationFactory>, IDisposable
{
    private readonly TestWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private readonly WireMockServer _authServiceMock;
    private readonly WireMockServer _inventoryServiceMock;
    private readonly WireMockServer _salesServiceMock;

    public GatewayRoutingTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();

        // Setup WireMock servers for downstream services
        _authServiceMock = WireMockServer.Start(9001);
        _inventoryServiceMock = WireMockServer.Start(9002);
        _salesServiceMock = WireMockServer.Start(9003);

        SetupMockServices();
    }

    private void SetupMockServices()
    {
        // Setup Auth Service mock responses
        _authServiceMock
            .Given(Request.Create().WithPath("/api/auth/login").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody(JsonSerializer.Serialize(new { token = "mock-jwt-token", userId = "test-user" })));

        // Setup Inventory Service mock responses
        _inventoryServiceMock
            .Given(Request.Create().WithPath("/api/products").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody(JsonSerializer.Serialize(new[] 
                { 
                    new { id = 1, name = "Test Product", price = 10.99, stockQuantity = 100 }
                })));

        _inventoryServiceMock
            .Given(Request.Create().WithPath("/api/products/1").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody(JsonSerializer.Serialize(new { id = 1, name = "Test Product", price = 10.99, stockQuantity = 100 })));

        // Setup Sales Service mock responses
        _salesServiceMock
            .Given(Request.Create().WithPath("/api/orders").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody(JsonSerializer.Serialize(new[] 
                { 
                    new { id = 1, customerId = "test-user", totalAmount = 10.99, status = "Pending" }
                })));
    }

    [Fact]
    public async Task Gateway_Should_Route_Auth_Requests_To_Auth_Service()
    {
        // Arrange
        var loginRequest = new { username = "testuser", password = "testpass" };
        var content = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PostAsync("/api/auth/login", content);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var responseData = JsonSerializer.Deserialize<JsonElement>(responseContent);
        
        Assert.True(responseData.TryGetProperty("token", out _));
        Assert.True(responseData.TryGetProperty("userId", out _));

        // Verify the request was routed to the auth service
        var authServiceRequests = _authServiceMock.LogEntries;
        Assert.Single(authServiceRequests.Where(r => r.RequestMessage.Path == "/api/auth/login"));
    }

    [Fact]
    public async Task Gateway_Should_Route_Inventory_Requests_To_Inventory_Service_With_Valid_Token()
    {
        // Arrange
        var validToken = JwtTokenHelper.GenerateValidToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", validToken);

        // Act
        var response = await _client.GetAsync("/api/inventory/products");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var products = JsonSerializer.Deserialize<JsonElement[]>(responseContent);
        
        Assert.Single(products);
        Assert.Equal("Test Product", products[0].GetProperty("name").GetString());

        // Verify the request was routed to the inventory service
        var inventoryServiceRequests = _inventoryServiceMock.LogEntries;
        Assert.Single(inventoryServiceRequests.Where(r => r.RequestMessage.Path == "/api/products"));
    }

    [Fact]
    public async Task Gateway_Should_Route_Sales_Requests_To_Sales_Service_With_Valid_Token()
    {
        // Arrange
        var validToken = JwtTokenHelper.GenerateValidToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", validToken);

        // Act
        var response = await _client.GetAsync("/api/sales/orders");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var orders = JsonSerializer.Deserialize<JsonElement[]>(responseContent);
        
        Assert.Single(orders);
        Assert.Equal("test-user", orders[0].GetProperty("customerId").GetString());

        // Verify the request was routed to the sales service
        var salesServiceRequests = _salesServiceMock.LogEntries;
        Assert.Single(salesServiceRequests.Where(r => r.RequestMessage.Path == "/api/orders"));
    }

    [Fact]
    public async Task Gateway_Should_Reject_Inventory_Requests_Without_Token()
    {
        // Arrange - No authorization header set

        // Act
        var response = await _client.GetAsync("/api/inventory/products");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
        
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        Assert.Equal("UNAUTHORIZED", error.GetProperty("code").GetString());
        Assert.Contains("Authentication required", error.GetProperty("message").GetString());

        // Verify no request was made to the inventory service
        var inventoryServiceRequests = _inventoryServiceMock.LogEntries;
        Assert.Empty(inventoryServiceRequests);
    }

    [Fact]
    public async Task Gateway_Should_Reject_Sales_Requests_Without_Token()
    {
        // Arrange - No authorization header set

        // Act
        var response = await _client.GetAsync("/api/sales/orders");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
        
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        Assert.Equal("UNAUTHORIZED", error.GetProperty("code").GetString());

        // Verify no request was made to the sales service
        var salesServiceRequests = _salesServiceMock.LogEntries;
        Assert.Empty(salesServiceRequests);
    }

    [Fact]
    public async Task Gateway_Should_Reject_Requests_With_Invalid_Token()
    {
        // Arrange
        var invalidToken = JwtTokenHelper.GenerateInvalidToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", invalidToken);

        // Act
        var response = await _client.GetAsync("/api/inventory/products");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
        
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        Assert.Equal("UNAUTHORIZED", error.GetProperty("code").GetString());

        // Verify no request was made to the inventory service
        var inventoryServiceRequests = _inventoryServiceMock.LogEntries;
        Assert.Empty(inventoryServiceRequests);
    }

    [Fact]
    public async Task Gateway_Should_Reject_Requests_With_Expired_Token()
    {
        // Arrange
        var expiredToken = JwtTokenHelper.GenerateExpiredToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", expiredToken);

        // Act
        var response = await _client.GetAsync("/api/inventory/products");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
        
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        Assert.Equal("UNAUTHORIZED", error.GetProperty("code").GetString());

        // Verify the Token-Expired header is set
        Assert.True(response.Headers.Contains("Token-Expired"));
        Assert.Equal("true", response.Headers.GetValues("Token-Expired").First());

        // Verify no request was made to the inventory service
        var inventoryServiceRequests = _inventoryServiceMock.LogEntries;
        Assert.Empty(inventoryServiceRequests);
    }

    [Fact]
    public async Task Gateway_Should_Route_Specific_Product_Requests_Correctly()
    {
        // Arrange
        var validToken = JwtTokenHelper.GenerateValidToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", validToken);

        // Act
        var response = await _client.GetAsync("/api/inventory/products/1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var product = JsonSerializer.Deserialize<JsonElement>(responseContent);
        
        Assert.Equal(1, product.GetProperty("id").GetInt32());
        Assert.Equal("Test Product", product.GetProperty("name").GetString());

        // Verify the request was routed correctly with the ID parameter
        var inventoryServiceRequests = _inventoryServiceMock.LogEntries;
        Assert.Single(inventoryServiceRequests.Where(r => r.RequestMessage.Path == "/api/products/1"));
    }

    [Fact]
    public async Task Gateway_Should_Handle_Downstream_Service_Unavailable()
    {
        // Arrange
        var validToken = JwtTokenHelper.GenerateValidToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", validToken);
        
        // Stop the inventory service to simulate unavailability
        _inventoryServiceMock.Stop();

        // Act
        var response = await _client.GetAsync("/api/inventory/products");

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    public void Dispose()
    {
        _authServiceMock?.Stop();
        _inventoryServiceMock?.Stop();
        _salesServiceMock?.Stop();
        _client?.Dispose();
    }
}