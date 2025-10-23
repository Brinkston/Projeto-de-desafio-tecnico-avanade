#!/bin/bash

set -e

echo "🚀 Starting E-commerce Platform in Development Mode..."

# Check if Docker is running
if ! docker info > /dev/null 2>&1; then
    echo "❌ Docker is not running. Please start Docker and try again."
    exit 1
fi

# Load development environment variables
if [ -f .env.development ]; then
    echo "📋 Loading development environment variables..."
    export $(cat .env.development | grep -v '^#' | xargs)
else
    echo "⚠️  .env.development not found, using defaults..."
fi

# Create network if it doesn't exist
docker network create ecommerce-network 2>/dev/null || true

# Start the platform
echo "🐳 Starting Docker containers..."
docker-compose --env-file .env.development up --build -d

# Wait for services to be healthy
echo "⏳ Waiting for services to be healthy..."
timeout=300
elapsed=0

while [ $elapsed -lt $timeout ]; do
    if docker-compose ps | grep -q "Up (healthy)"; then
        healthy_count=$(docker-compose ps | grep -c "Up (healthy)" || true)
        total_services=7  # auth-service, inventory-service, sales-service, api-gateway, auth-db, inventory-db, sales-db, rabbitmq
        
        if [ $healthy_count -ge 4 ]; then  # At least the main services should be healthy
            echo "✅ Services are healthy!"
            break
        fi
    fi
    
    echo "⏳ Waiting for services to start... ($elapsed/$timeout seconds)"
    sleep 10
    elapsed=$((elapsed + 10))
done

if [ $elapsed -ge $timeout ]; then
    echo "⚠️  Timeout waiting for services to be healthy. Check logs with: docker-compose logs"
fi

# Run database migrations and seeding
echo "🗄️  Running database migrations and seeding..."
docker-compose exec -T auth-service dotnet ef database update || echo "⚠️  Auth service migration failed"
docker-compose exec -T inventory-service dotnet ef database update || echo "⚠️  Inventory service migration failed"
docker-compose exec -T sales-service dotnet ef database update || echo "⚠️  Sales service migration failed"

echo ""
echo "🎉 Development environment started successfully!"
echo ""
echo "🌐 Services are available at:"
echo "  - API Gateway: http://localhost:${GATEWAY_PORT:-5000}"
echo "  - RabbitMQ Management: http://localhost:${RABBITMQ_MANAGEMENT_PORT:-15672}"
echo "  - Auth Database: localhost:${AUTH_DB_PORT:-1433}"
echo "  - Inventory Database: localhost:${INVENTORY_DB_PORT:-1434}"
echo "  - Sales Database: localhost:${SALES_DB_PORT:-1435}"
echo ""
echo "📋 Useful commands:"
echo "  docker-compose logs -f [service-name]  - View logs"
echo "  docker-compose ps                      - View service status"
echo "  ./scripts/stop.sh                      - Stop all services"
echo ""
echo "🔐 Default credentials:"
echo "  - RabbitMQ: guest/guest"
echo "  - Databases: sa/${DB_PASSWORD:-YourPassword123!}"