# E-commerce Microservices Deployment Guide

This guide provides comprehensive instructions for deploying the E-commerce Microservices Platform in different environments.

## Prerequisites

### Required Software
- **Docker Desktop** (Windows/Mac) or **Docker Engine** (Linux) - Version 20.10+
- **Docker Compose** - Version 2.0+
- **.NET 8.0 SDK** - For local development and building
- **Git** - For source code management

### System Requirements
- **Development**: 8GB RAM, 20GB disk space
- **Production**: 16GB RAM, 50GB disk space, 4+ CPU cores

## Quick Start

### 1. Clone and Build
```bash
git clone <repository-url>
cd ecommerce-microservices
./build.sh  # Linux/Mac
# or
build.bat   # Windows
```

### 2. Start Development Environment
```bash
./scripts/start-dev.sh  # Linux/Mac
# or
scripts\start-dev.bat   # Windows
```

### 3. Access Services
- **API Gateway**: http://localhost:5000
- **RabbitMQ Management**: http://localhost:15672 (guest/guest)
- **Databases**: localhost:1433, localhost:1434, localhost:1435

## Environment Configurations

### Development Environment

**Purpose**: Local development and testing

**Configuration**:
- Uses `.env.development` for environment variables
- Exposes all database ports for debugging
- Enables detailed logging
- Uses default credentials for convenience

**Start Command**:
```bash
./scripts/start-dev.sh
```

**Features**:
- Hot reload support
- Database access from host
- RabbitMQ management interface
- Detailed error logging

### Production Environment

**Purpose**: Production deployment with security and performance optimizations

**Configuration**:
- Uses `.env.production` for environment variables
- Databases not exposed externally
- Optimized resource limits
- SSL/HTTPS support
- Docker Swarm deployment

**Prerequisites**:
1. Copy and configure production environment:
   ```bash
   cp .env.example .env.production
   # Edit .env.production with production values
   ```

2. Configure SSL certificates (optional):
   ```bash
   mkdir certs
   # Place your SSL certificates in the certs directory
   ```

**Start Command**:
```bash
./scripts/start-prod.sh
```

**Features**:
- Service replication (2 replicas per service)
- Resource limits and reservations
- Network isolation
- Health checks and auto-restart

## Environment Variables

### Critical Production Variables
These **MUST** be changed from default values in production:

```bash
# Strong JWT secret (minimum 32 characters)
JWT_SECRET_KEY=your-production-jwt-secret-key-here

# Strong database password
DB_PASSWORD=YourStrongDatabasePassword123!

# RabbitMQ credentials
RABBITMQ_USER=your-rabbitmq-user
RABBITMQ_PASSWORD=YourStrongRabbitMQPassword123!

# SSL Certificate (if using HTTPS)
CERT_PATH=./certs
CERT_PASSWORD=YourCertificatePassword
```

### Optional Configuration Variables
```bash
# Logging level (Debug, Information, Warning, Error)
LOG_LEVEL=Warning

# JWT configuration
JWT_ISSUER=your-company-name
JWT_AUDIENCE=your-client-apps
JWT_EXPIRATION_MINUTES=30

# Port configuration
GATEWAY_PORT=80
GATEWAY_HTTPS_PORT=443
```

## Database Management

### Automatic Migrations
Migrations run automatically when services start. To run manually:

```bash
# Development
docker-compose exec auth-service dotnet ef database update
docker-compose exec inventory-service dotnet ef database update
docker-compose exec sales-service dotnet ef database update

# Production (Docker Swarm)
docker service exec ecommerce_auth-service dotnet ef database update
```

### Database Seeding
Initial data is seeded automatically. To re-seed:

```bash
./scripts/init-db.sh  # Linux/Mac
scripts\init-db.bat   # Windows
```

### Database Backup
```bash
# Backup all databases
docker-compose exec auth-db /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P $DB_PASSWORD -Q "BACKUP DATABASE AuthDB TO DISK = '/var/opt/mssql/backup/AuthDB.bak'"
docker-compose exec inventory-db /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P $DB_PASSWORD -Q "BACKUP DATABASE InventoryDB TO DISK = '/var/opt/mssql/backup/InventoryDB.bak'"
docker-compose exec sales-db /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P $DB_PASSWORD -Q "BACKUP DATABASE SalesDB TO DISK = '/var/opt/mssql/backup/SalesDB.bak'"
```

## Monitoring and Troubleshooting

### Service Status
```bash
# Development
docker-compose ps

# Production
docker service ls
docker stack ps ecommerce
```

### View Logs
```bash
# Development - All services
docker-compose logs -f

# Development - Specific service
docker-compose logs -f api-gateway

# Production - Specific service
docker service logs -f ecommerce_api-gateway
```

### Health Checks
All services include health checks. Unhealthy services will be automatically restarted.

```bash
# Check health status
docker-compose ps  # Shows health status
curl http://localhost:5000/health  # API Gateway health
```

### Common Issues

#### Services Not Starting
1. Check Docker is running: `docker info`
2. Check port conflicts: `netstat -tulpn | grep :5000`
3. Check logs: `docker-compose logs`

#### Database Connection Issues
1. Verify database is healthy: `docker-compose ps`
2. Check connection string in environment variables
3. Ensure database migrations completed: `docker-compose logs auth-service`

#### RabbitMQ Connection Issues
1. Check RabbitMQ is running: `docker-compose ps rabbitmq`
2. Verify RabbitMQ health: `curl http://localhost:15672`
3. Check message queue configuration

## Performance Tuning

### Resource Limits (Production)
Services are configured with resource limits:
- **API Services**: 512MB memory limit, 256MB reservation
- **Databases**: 2GB memory limit, 1GB reservation
- **RabbitMQ**: 1GB memory limit, 512MB reservation

### Scaling Services
```bash
# Scale specific service (production)
docker service scale ecommerce_api-gateway=3
docker service scale ecommerce_inventory-service=3
```

### Database Performance
- Use connection pooling (configured by default)
- Monitor database performance with SQL Server Management Studio
- Consider read replicas for high-traffic scenarios

## Security Considerations

### Production Security Checklist
- [ ] Change all default passwords
- [ ] Use strong JWT secret key
- [ ] Configure SSL certificates
- [ ] Remove database port exposure
- [ ] Disable RabbitMQ management interface
- [ ] Use Docker secrets for sensitive data
- [ ] Enable firewall rules
- [ ] Regular security updates

### Network Security
- Services communicate through internal Docker network
- Only API Gateway is exposed externally
- Database access restricted to application services

## Backup and Recovery

### Data Volumes
Important data is stored in Docker volumes:
- `auth_data`: Authentication database
- `inventory_data`: Product inventory database
- `sales_data`: Sales and orders database
- `rabbitmq_data`: Message queue data

### Backup Strategy
```bash
# Create volume backups
docker run --rm -v auth_data:/data -v $(pwd):/backup alpine tar czf /backup/auth_data.tar.gz -C /data .
docker run --rm -v inventory_data:/data -v $(pwd):/backup alpine tar czf /backup/inventory_data.tar.gz -C /data .
docker run --rm -v sales_data:/data -v $(pwd):/backup alpine tar czf /backup/sales_data.tar.gz -C /data .
```

### Recovery
```bash
# Restore volume backups
docker run --rm -v auth_data:/data -v $(pwd):/backup alpine tar xzf /backup/auth_data.tar.gz -C /data
```

## Maintenance

### Updates and Upgrades
1. Stop services: `./scripts/stop.sh`
2. Pull latest code: `git pull`
3. Rebuild: `./build.sh`
4. Start services: `./scripts/start-dev.sh` or `./scripts/start-prod.sh`

### Cleanup
```bash
# Remove all containers, images, and volumes
./scripts/clean.sh  # Linux/Mac
scripts\clean.bat   # Windows

# Clean unused Docker resources
docker system prune -a
```

## Support

### Useful Commands
```bash
# View all containers
docker ps -a

# View resource usage
docker stats

# Access service shell
docker-compose exec api-gateway /bin/bash

# View Docker networks
docker network ls

# View Docker volumes
docker volume ls
```

### Log Locations
- **Application Logs**: Available via `docker-compose logs`
- **Database Logs**: Inside container at `/var/opt/mssql/log/`
- **RabbitMQ Logs**: Available via management interface

For additional support, check the project documentation or create an issue in the repository.