# Database Setup and Initialization

This document describes the database initialization and migration setup for the E-commerce Microservices platform.

## Overview

The platform uses three separate SQL Server databases:
- **AuthDB**: User authentication and authorization data
- **InventoryDB**: Product inventory and stock management
- **SalesDB**: Order and sales transaction data

Each service automatically handles database migrations and seeding on startup with retry logic for container orchestration.

## Quick Setup

### Option 1: Automated Setup (Recommended)

Run the setup script to create migrations, start databases, and apply initial data:

**Windows:**
```cmd
scripts\setup-databases.bat
```

**Linux/macOS:**
```bash
./scripts/setup-databases.sh
```

### Option 2: Manual Setup

1. **Create migrations:**
   ```cmd
   scripts\create-migrations.bat
   ```

2. **Start database containers:**
   ```cmd
   docker-compose -f docker-compose.dev.yml up -d auth-db inventory-db sales-db
   ```

3. **Apply migrations:**
   ```cmd
   scripts\init-databases.bat
   ```

## Database Configuration

### Connection Strings

**Development (Local):**
- AuthDB: `Server=localhost,1433;Database=AuthDB;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;`
- InventoryDB: `Server=localhost,1434;Database=InventoryDB;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;`
- SalesDB: `Server=localhost,1435;Database=SalesDB;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;`

**Docker Compose:**
- AuthDB: `Server=auth-db;Database=AuthDB;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;`
- InventoryDB: `Server=inventory-db;Database=InventoryDB;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;`
- SalesDB: `Server=sales-db;Database=SalesDB;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;`

### Database Ports

- AuthDB: 1433 (external), 1433 (internal)
- InventoryDB: 1434 (external), 1433 (internal)
- SalesDB: 1435 (external), 1433 (internal)

## Automatic Features

### Migration Execution

Each service automatically:
1. Checks database connectivity with retry logic (10 attempts, 5-second delays)
2. Applies pending Entity Framework migrations
3. Seeds initial data if database is empty
4. Logs all operations for debugging

### Health Checks

Each service provides health check endpoints:
- `/health` - Overall service health including database connectivity
- `/health/ready` - Service readiness for load balancer
- `/health/live` - Service liveness for container orchestration

### Retry Logic

Database initialization includes robust retry logic:
- **Max Retries**: 10 attempts
- **Delay**: 5 seconds between attempts
- **Timeout**: Configurable per operation
- **Logging**: Detailed logs for each attempt

## Initial Seed Data

### AuthService
- **Admin User**: admin@ecommerce.com / Admin123!
- **Manager User**: manager@ecommerce.com / Manager123!
- **Customer Users**: customer1@example.com, customer2@example.com, customer3@example.com / Customer123!

### InventoryService
- 8 sample products with realistic data
- Stock quantities ranging from 25-200 units
- Categories: Electronics, Accessories, Computing

### SalesService
- 3 sample orders with different statuses
- Order items linked to inventory products
- Realistic pricing and quantities

## Docker Health Checks

### Database Containers
- **Test Command**: SQL Server connectivity check
- **Interval**: 10 seconds
- **Timeout**: 3 seconds
- **Retries**: 10
- **Start Period**: 10 seconds

### Service Containers
- **Test Command**: HTTP health check via curl
- **Interval**: 30 seconds
- **Timeout**: 10 seconds
- **Retries**: 3
- **Start Period**: 40 seconds

## Troubleshooting

### Common Issues

1. **Database Connection Timeout**
   - Increase wait time in initialization scripts
   - Check Docker container logs: `docker logs <container-name>`
   - Verify SQL Server is accepting connections

2. **Migration Failures**
   - Ensure Entity Framework tools are installed: `dotnet tool install --global dotnet-ef`
   - Check connection string format
   - Verify database permissions

3. **Seeding Errors**
   - Check for duplicate data constraints
   - Verify foreign key relationships
   - Review application logs for detailed error messages

### Useful Commands

**Check database container status:**
```cmd
docker ps
docker logs auth-db
docker logs inventory-db
docker logs sales-db
```

**Manual migration commands:**
```cmd
dotnet ef database update --project src\Services\AuthService
dotnet ef database update --project src\Services\InventoryService
dotnet ef database update --project src\Services\SalesService
```

**Reset databases:**
```cmd
docker-compose down -v
docker volume prune -f
```

## Production Considerations

### Security
- Change default SA password
- Use Azure Key Vault or similar for connection strings
- Enable SQL Server authentication logging
- Configure network security groups

### Performance
- Configure appropriate connection pool sizes
- Set up database monitoring and alerting
- Consider read replicas for high-traffic scenarios
- Implement database backup strategies

### Monitoring
- Enable Application Insights or similar APM
- Set up database performance monitoring
- Configure health check alerting
- Monitor migration execution times

## Environment Variables

### Required for All Services
```env
ConnectionStrings__DefaultConnection=<database-connection-string>
```

### Optional Configuration
```env
# Database retry configuration
Database__MaxRetries=10
Database__RetryDelaySeconds=5

# Health check configuration
HealthCheck__TimeoutSeconds=30
HealthCheck__IntervalSeconds=30
```