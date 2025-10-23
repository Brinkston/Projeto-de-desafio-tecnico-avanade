# Project Structure

This document outlines the complete project structure created for the E-commerce Microservices Platform.

## Solution Structure

```
EcommerceMicroservices/
├── .kiro/                          # Kiro configuration
│   └── specs/
│       └── ecommerce-microservices/
├── src/                            # Source code
│   ├── ApiGateway/                 # API Gateway service
│   ├── Services/                   # Microservices
│   │   ├── AuthService/           # Authentication service
│   │   ├── InventoryService/      # Inventory management service
│   │   └── SalesService/          # Sales management service
│   └── Shared/                    # Shared libraries
│       ├── Shared.Authentication/ # JWT authentication utilities
│       ├── Shared.Messaging/      # RabbitMQ messaging infrastructure
│       └── Shared.Models/         # Common data models and DTOs
├── docker-compose.yml             # Full platform orchestration
├── docker-compose.dev.yml         # Development environment (databases only)
├── EcommerceMicroservices.sln     # .NET solution file
├── build.sh                       # Linux/Mac build script
├── build.bat                      # Windows build script
├── .dockerignore                  # Docker ignore file
└── README.md                      # Project documentation
```

## Services Overview

### API Gateway (Port 5000)
- **Technology**: Ocelot API Gateway
- **Purpose**: Single entry point, request routing, authentication
- **Dependencies**: Shared.Authentication

### Authentication Service
- **Technology**: .NET 8 Web API
- **Purpose**: User authentication, JWT token management
- **Database**: SQL Server (auth-db, port 1433)
- **Dependencies**: Shared.Models, Shared.Authentication

### Inventory Service
- **Technology**: .NET 8 Web API
- **Purpose**: Product catalog, stock management
- **Database**: SQL Server (inventory-db, port 1434)
- **Message Queue**: RabbitMQ consumer for stock updates
- **Dependencies**: Shared.Models, Shared.Messaging, Shared.Authentication

### Sales Service
- **Technology**: .NET 8 Web API
- **Purpose**: Order processing, sales management
- **Database**: SQL Server (sales-db, port 1435)
- **Message Queue**: RabbitMQ publisher for stock reduction events
- **External Services**: HTTP client for Inventory Service
- **Dependencies**: Shared.Models, Shared.Messaging, Shared.Authentication

## Infrastructure Components

### Databases
- **auth-db**: SQL Server 2022 (Port 1433)
- **inventory-db**: SQL Server 2022 (Port 1434)
- **sales-db**: SQL Server 2022 (Port 1435)

### Message Broker
- **RabbitMQ**: Message broker with management UI
  - AMQP Port: 5672
  - Management UI: 15672
  - Default credentials: guest/guest

## Docker Configuration

### Full Platform (docker-compose.yml)
- All services with their dependencies
- Complete networking setup
- Production-ready configuration

### Development Environment (docker-compose.dev.yml)
- Only databases and RabbitMQ
- For running services locally during development

## Build and Run Instructions

### Using Docker (Recommended)
```bash
# Full platform
docker-compose up --build

# Development environment only
docker-compose -f docker-compose.dev.yml up
```

### Local Development
```bash
# Build solution
dotnet build EcommerceMicroservices.sln

# Run individual service
dotnet run --project src/Services/InventoryService
```

### Using Build Scripts
```bash
# Linux/Mac
./build.sh

# Windows
build.bat
```

## Key Features Implemented

✅ **Project Structure**: Complete solution with proper separation of concerns
✅ **Docker Support**: Full containerization with multi-stage builds
✅ **Service Orchestration**: Docker Compose configuration for all services
✅ **Database Setup**: Separate SQL Server instances for each service
✅ **Message Broker**: RabbitMQ configuration for async communication
✅ **API Gateway**: Ocelot configuration with routing rules
✅ **Shared Libraries**: Common code organization for reusability
✅ **Configuration**: Environment-specific settings for all services
✅ **Documentation**: Comprehensive README and project structure docs

## Next Steps

The project structure is now ready for implementation. The next tasks will involve:

1. Implementing shared infrastructure and common libraries
2. Creating authentication service functionality
3. Building inventory management features
4. Developing sales processing capabilities
5. Setting up API Gateway routing and security
6. Configuring database schemas and migrations
7. Implementing error handling and logging

Each service has placeholder Program.cs files and basic configuration. The actual business logic, data models, and API controllers will be implemented in subsequent tasks.