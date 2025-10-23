#!/bin/bash

echo "🧹 Cleaning up E-commerce Platform resources..."

# Stop all services first
./scripts/stop.sh

echo ""
echo "🗑️  Removing containers, images, and volumes..."

# Remove containers
echo "Removing containers..."
docker-compose down --remove-orphans

# Remove images
echo "Removing images..."
docker images | grep -E "(ecommerce|api-gateway|auth-service|inventory-service|sales-service)" | awk '{print $3}' | xargs -r docker rmi -f

# Remove volumes
echo "Removing volumes..."
docker volume ls | grep -E "(auth_data|inventory_data|sales_data|rabbitmq_data)" | awk '{print $2}' | xargs -r docker volume rm

# Remove network
echo "Removing network..."
docker network rm ecommerce-network 2>/dev/null || true

# Clean up unused resources
echo "Cleaning up unused Docker resources..."
docker system prune -f

echo ""
echo "✅ Cleanup completed!"
echo ""
echo "⚠️  Note: This removed all project containers, images, and data volumes."
echo "You will need to rebuild and restart to use the platform again."