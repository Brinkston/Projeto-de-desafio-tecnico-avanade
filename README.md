# E-commerce Microservices Platform

A microservices-based e-commerce platform built with .NET 8, featuring inventory management, sales processing, and authentication services.

## Architecture

The platform consists of the following services:

- **API Gateway**: Entry point for all client requests using Ocelot
- **Authentication Service**: JWT-based user authentication and authorization
- **Inventory Service**: Product catalog and stock management
- **Sales Service**: Order processing and management

## Prerequisites

- Docker and Docker Compose
- .NET 8 SDK (for local development)

## Quick Start

1. Clone the repository
2. Run the entire platform using Docker Compose:

```bash
docker-compose up --build
```

3. Access the services:
   - API Gateway: http://localhost:5000
   - RabbitMQ Management: http://localhost:15672 (guest/guest)

## Services

### API Gateway (Port 5000)
- Routes requests to appropriate microservices
- Handles authentication and authorization
- Provides unified API interface

### Authentication Service
- User registration and login
- JWT token generation and validation
- User management

### Inventory Service
- Product CRUD operations
- Stock quantity management
- Processes stock reduction messages from RabbitMQ

### Sales Service
- Order creation and management
- Inventory validation before order processing
- Publishes stock reduction events to RabbitMQ

## Database

Each service has its own SQL Server database:
- Authentication DB (Port 1433)
- Inventory DB (Port 1434)
- Sales DB (Port 1435)

## Message Broker

RabbitMQ is used for asynchronous communication between services:
- Management UI: http://localhost:15672
- Default credentials: guest/guest

## Development

To run services individually for development:

```bash
# Restore dependencies
dotnet restore

# Run a specific service
dotnet run --project src/Services/InventoryService
```

## Environment Variables

Key environment variables for configuration:
- `ConnectionStrings__DefaultConnection`: Database connection string
- `RabbitMQ__ConnectionString`: RabbitMQ connection string
- `JWT__SecretKey`: JWT signing key
- `JWT__Issuer`: JWT issuer
- `JWT__Audience`: JWT audience

## API Endpoints

### Authentication
- POST `/api/auth/register` - Register new user
- POST `/api/auth/login` - User login
- GET `/api/auth/validate` - Validate JWT token

### Inventory (via Gateway: `/api/inventory`)
- GET `/api/products` - List all products
- GET `/api/products/{id}` - Get product by ID
- POST `/api/products` - Create new product
- PUT `/api/products/{id}` - Update product
- DELETE `/api/products/{id}` - Delete product

### Sales (via Gateway: `/api/sales`)
- GET `/api/orders` - List user orders
- GET `/api/orders/{id}` - Get order by ID
- POST `/api/orders` - Create new order
- PUT `/api/orders/{id}/status` - Update order status