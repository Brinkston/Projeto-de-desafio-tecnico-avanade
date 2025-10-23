using EndToEnd.Tests.Helpers;
using EndToEnd.Tests.Infrastructure;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Xunit;

namespace EndToEnd.Tests.Integration;

/// <summary>
/// End-to-end integration tests for authentication flow through API Gateway
/// Tests Requirements: 4.1, 5.1, 5.2, 5.3
/// </summary>
public class AuthenticationFlowTests : IClassFixture<TestContainerSetup>, IAsyncLifetime
{
    private readonly TestContainerSetup _containerSetup;
    private TestWebApplicationFactory _gatewayFactory = null!;
    private TestWebApplicationFactory _authFactory = null!;
    private TestWebApplicationFactory _inventoryFactory = null!;
    private TestWebApplicationFactory _salesFactory = null!;
    
    private HttpClient _gatewayClient = null!;
    private HttpClient _authClient = null!;

    public AuthenticationFlowTests(TestContainerSetup containerSetup)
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
        _gatewayClient = _gatewayFactory.CreateClient();

        // Seed test data
        await TestDataHelper.SeedTestDataAsync(_authFactory.Services);
        await TestDataHelper.SeedTestDataAsync(_inventoryFactory.Services);
    }

    [Fact]
    public async Task Authentication_Should_Allow_User_Login_And_Return_Valid_Token()
    {
        // Arrange
        var loginRequest = new { username = "testuser", password = "testpass123" };
        var content = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");

        // Act
        var response = await _authClient.PostAsync("/api/auth/login", content);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var loginResult = JsonSerializer.Deserialize<JsonElement>(responseContent);
        
        Assert.True(loginResult.TryGetProperty("token", out var tokenProperty));
        Assert.True(loginResult.TryGetProperty("userId", out var userIdProperty));
        
        var token = tokenProperty.GetString();
        var userId = userIdProperty.GetString();
        
        Assert.NotNull(token);
        Assert.NotNull(userId);
        Assert.NotEmpty(token);
        Assert.NotEmpty(userId);
    }

    [Fact]
    public async Task Authentication_Should_Reject_Invalid_Credentials()
    {
        // Arrange
        var loginRequest = new { username = "testuser", password = "wrongpassword" };
        var content = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");

        // Act
        var response = await _authClient.PostAsync("/api/auth/login", content);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
        
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        Assert.Contains("invalid credentials", error.GetProperty("message").GetString().ToLower());
    }

    [Fact]
    public async Task Authentication_Should_Reject_Nonexistent_User()
    {
        // Arrange
        var loginRequest = new { username = "nonexistentuser", password = "anypassword" };
        var content = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");

        // Act
        var response = await _authClient.PostAsync("/api/auth/login", content);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
        
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        Assert.Contains("invalid credentials", error.GetProperty("message").GetString().ToLower());
    }

    [Fact]
    public async Task Gateway_Should_Allow_Access_With_Valid_Token()
    {
        // Arrange - Get valid token
        var loginRequest = new { username = "testuser", password = "testpass123" };
        var loginContent = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");
        
        var loginResponse = await _gatewayClient.PostAsync("/api/auth/login", loginContent);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        
        var loginResult = JsonSerializer.Deserialize<JsonElement>(await loginResponse.Content.ReadAsStringAsync());
        var token = loginResult.GetProperty("token").GetString();

        // Set authorization header
        _gatewayClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act - Access protected endpoint through gateway
        var response = await _gatewayClient.GetAsync("/api/inventory/products");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var products = JsonSerializer.Deserialize<JsonElement[]>(responseContent);
        
        Assert.NotEmpty(products);
    }

    [Fact]
    public async Task Gateway_Should_Reject_Access_Without_Token()
    {
        // Arrange - No authorization header

        // Act
        var response = await _gatewayClient.GetAsync("/api/inventory/products");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Gateway_Should_Reject_Access_With_Invalid_Token()
    {
        // Arrange
        var invalidToken = JwtTokenHelper.GenerateInvalidToken();
        _gatewayClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", invalidToken);

        // Act
        var response = await _gatewayClient.GetAsync("/api/inventory/products");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Gateway_Should_Reject_Access_With_Expired_Token()
    {
        // Arrange
        var expiredToken = JwtTokenHelper.GenerateExpiredToken();
        _gatewayClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", expiredToken);

        // Act
        var response = await _gatewayClient.GetAsync("/api/inventory/products");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Gateway_Should_Allow_Sales_Access_With_Valid_Token()
    {
        // Arrange - Get valid token
        var loginRequest = new { username = "testuser", password = "testpass123" };
        var loginContent = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");
        
        var loginResponse = await _gatewayClient.PostAsync("/api/auth/login", loginContent);
        var loginResult = JsonSerializer.Deserialize<JsonElement>(await loginResponse.Content.ReadAsStringAsync());
        var token = loginResult.GetProperty("token").GetString();

        _gatewayClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act - Access sales endpoint through gateway
        var response = await _gatewayClient.GetAsync("/api/sales/orders");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var orders = JsonSerializer.Deserialize<JsonElement[]>(responseContent);
        
        Assert.NotNull(orders);
    }

    [Fact]
    public async Task Gateway_Should_Reject_Sales_Access_Without_Token()
    {
        // Arrange - No authorization header

        // Act
        var response = await _gatewayClient.GetAsync("/api/sales/orders");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Authentication_Should_Support_User_Registration()
    {
        // Arrange
        var registerRequest = new 
        { 
            username = "newuser", 
            email = "newuser@example.com", 
            password = "newpass123" 
        };
        var content = new StringContent(JsonSerializer.Serialize(registerRequest), Encoding.UTF8, "application/json");

        // Act
        var response = await _authClient.PostAsync("/api/auth/register", content);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var registerResult = JsonSerializer.Deserialize<JsonElement>(responseContent);
        
        Assert.True(registerResult.TryGetProperty("userId", out var userIdProperty));
        Assert.True(registerResult.TryGetProperty("username", out var usernameProperty));
        
        var userId = userIdProperty.GetString();
        var username = usernameProperty.GetString();
        
        Assert.NotNull(userId);
        Assert.Equal("newuser", username);

        // Verify user can login with new credentials
        var loginRequest = new { username = "newuser", password = "newpass123" };
        var loginContent = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");
        
        var loginResponse = await _authClient.PostAsync("/api/auth/login", loginContent);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    [Fact]
    public async Task Authentication_Should_Reject_Duplicate_Username_Registration()
    {
        // Arrange
        var registerRequest = new 
        { 
            username = "testuser", // Already exists in test data
            email = "duplicate@example.com", 
            password = "newpass123" 
        };
        var content = new StringContent(JsonSerializer.Serialize(registerRequest), Encoding.UTF8, "application/json");

        // Act
        var response = await _authClient.PostAsync("/api/auth/register", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
        
        Assert.True(errorResponse.TryGetProperty("error", out var error));
        Assert.Contains("username", error.GetProperty("message").GetString().ToLower());
    }

    public async Task DisposeAsync()
    {
        _gatewayClient?.Dispose();
        _authClient?.Dispose();
        
        if (_gatewayFactory != null) await _gatewayFactory.DisposeAsync();
        if (_authFactory != null) await _authFactory.DisposeAsync();
        if (_inventoryFactory != null) await _inventoryFactory.DisposeAsync();
        if (_salesFactory != null) await _salesFactory.DisposeAsync();
    }
}