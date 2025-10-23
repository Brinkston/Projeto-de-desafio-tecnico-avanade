#!/bin/bash

echo "🛑 Stopping E-commerce Platform..."

# Check if running in swarm mode (production)
if docker info | grep -q "Swarm: active" && docker stack ls | grep -q "ecommerce"; then
    echo "🐳 Removing production stack..."
    docker stack rm ecommerce
    
    echo "⏳ Waiting for stack to be removed..."
    while docker stack ls | grep -q "ecommerce"; do
        sleep 2
    done
    
    echo "✅ Production stack removed successfully!"
else
    # Development mode - use docker-compose
    echo "🐳 Stopping development containers..."
    docker-compose down
    
    echo "✅ Development containers stopped successfully!"
fi

echo ""
echo "📋 Additional cleanup options:"
echo "  ./scripts/clean.sh  - Remove all containers, images, and volumes"
echo "  docker system prune - Clean up unused Docker resources"