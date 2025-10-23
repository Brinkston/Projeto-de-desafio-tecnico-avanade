using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using AuthService.Data;
using AuthService.Services;
using InventoryService.Data;
using SalesService.Data;
using SalesService.Services;
using SalesService.Repositories;
using SalesService.Configuration;
using Shared.Authentication.Configuration;
using Shared.Authentication.Services;
using Shared.Messaging.Extensions;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

namespace EndToEnd.Tests.Infrastructure;

/// <summary>
/// Test startup for AuthService
/// </summary>
public class AuthServiceTestStartup
{
    public AuthServiceTestStartup(IConfiguration configuration)
    {
        Configuration = configuration;
    }

    public IConfiguration Configuration { get; }

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddControllers();
        
        // Configure Entity Framework
        services.AddDbContext<AuthDbContext>(options =>
            options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));

        // Configure JWT settings
        var jwtSettings = new JwtSettings();
        Configuration.GetSection(JwtSettings.SectionName).Bind(jwtSettings);
        services.AddSingleton(jwtSettings);

        // Register services
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IUserService, UserService>();

        // Configure JWT authentication
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                    ClockSkew = TimeSpan.FromMinutes(jwtSettings.ClockSkewMinutes)
                };
            });

        services.AddAuthorization();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
}

/// <summary>
/// Test startup for InventoryService
/// </summary>
public class InventoryServiceTestStartup
{
    public InventoryServiceTestStartup(IConfiguration configuration)
    {
        Configuration = configuration;
    }

    public IConfiguration Configuration { get; }

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddControllers();
        
        // Configure Entity Framework
        services.AddDbContext<InventoryDbContext>(options =>
            options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));

        // Configure JWT Authentication
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = Configuration["JWT:Issuer"],
                    ValidAudience = Configuration["JWT:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(Configuration["JWT:SecretKey"]!))
                };
            });

        // Register application services
        services.AddScoped<InventoryService.Repositories.IProductRepository, InventoryService.Repositories.ProductRepository>();
        services.AddScoped<InventoryService.Services.IProductService, InventoryService.Services.ProductService>();

        // Register RabbitMQ messaging services (but don't start background service in tests)
        services.AddRabbitMQMessaging(Configuration);
        services.AddMessageConsumer<Shared.Messaging.Contracts.StockReductionEvent>();
        services.AddMessageHandler<Shared.Messaging.Contracts.StockReductionEvent, InventoryService.MessageHandlers.StockReductionHandler>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
}

/// <summary>
/// Test startup for SalesService
/// </summary>
public class SalesServiceTestStartup
{
    public SalesServiceTestStartup(IConfiguration configuration)
    {
        Configuration = configuration;
    }

    public IConfiguration Configuration { get; }

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddControllers();
        
        // Add Entity Framework
        services.AddDbContext<SalesDbContext>(options =>
            options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));

        // Add JWT Authentication
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = Configuration["JWT:Issuer"],
                    ValidAudience = Configuration["JWT:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(Configuration["JWT:SecretKey"]!))
                };
            });

        // Configure Inventory Service settings
        var inventorySettings = new InventoryServiceSettings();
        Configuration.GetSection(InventoryServiceSettings.SectionName).Bind(inventorySettings);
        services.AddSingleton(inventorySettings);

        // Add HTTP Client for Inventory Service
        services.AddHttpClient<IInventoryService, SalesService.Services.InventoryService>(client =>
        {
            client.BaseAddress = new Uri(inventorySettings.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(inventorySettings.TimeoutSeconds);
        });

        // Add RabbitMQ messaging
        services.AddRabbitMQMessaging(Configuration);

        // Register application services
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderService, OrderService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
}

/// <summary>
/// Test startup for ApiGateway
/// </summary>
public class ApiGatewayTestStartup
{
    public ApiGatewayTestStartup(IConfiguration configuration)
    {
        Configuration = configuration;
    }

    public IConfiguration Configuration { get; }

    public void ConfigureServices(IServiceCollection services)
    {
        // Add Ocelot
        services.AddOcelot();

        // Add JWT Authentication
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = Configuration["JWT:Issuer"],
                    ValidAudience = Configuration["JWT:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(Configuration["JWT:SecretKey"]!))
                };
            });

        // Add CORS
        services.AddCors(options =>
        {
            options.AddPolicy("TestCors", policy =>
            {
                policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader();
            });
        });
    }

    public async void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        app.UseCors("TestCors");
        app.UseAuthentication();
        await app.UseOcelot();
    }
}