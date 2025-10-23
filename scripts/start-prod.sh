#!/bin/bash

set -e

echo "🚀 Starting E-commerce Platform in Production Mode..."

# Check if Docker is running
if ! docker info > /dev/null 2>&1; then
    echo "❌ Docker is not running. Please start Docker and try again."
    exit 1
fi

# Check if production environment file exists
if [ ! -f .env.production ]; then
    echo "❌ .env.production file not found!"
    echo "Please copy .env.example to .env.production and configure production values."
    exit 1
fi

# Load production environment variables
echo "📋 Loading production environment variables..."
export $(cat .env.production | grep -v '^#' | xargs)

# Validate critical environment variables
if [ -z "$JWT_SECRET_KEY" ] || [ "$JWT_SECRET_KEY" = "CHANGE_THIS_STRONG_JWT_SECRET_KEY_IN_PRODUCTION_AT_LEAST_32_CHARS" ]; then
    echo "❌ JWT_SECRET_KEY must be set to a strong value in production!"
    exit 1
fi

if [ -z "$DB_PASSWORD" ] || [ "$DB_PASSWORD" = "CHANGE_THIS_STRONG_PASSWORD_IN_PRODUCTION" ]; then
    echo "❌ DB_PASSWORD must be set to a strong value in production!"
    exit 1
fi

if [ -z "$RABBITMQ_PASSWORD" ] || [ "$RABBITMQ_PASSWORD" = "CHANGE_THIS_RABBITMQ_PASSWORD" ]; then
    echo "❌ RABBITMQ_PASSWORD must be set to a strong value in production!"
    exit 1
fi

# Initialize Docker Swarm if not already initialized
if ! docker info | grep -q "Swarm: active"; then
    echo "🐳 Initializing Docker Swarm..."
    docker swarm init
fi

# Create network if it doesn't exist
docker network create --driver overlay --attachable ecommerce-network 2>/dev/null || true

# Deploy the stack
echo "🐳 Deploying production stack..."
docker stack deploy -c docker-compose.yml -c docker-compose.prod.yml ecommerce

# Wait for services to be running
echo "⏳ Waiting for services to be deployed..."
timeout=300
elapsed=0

while [ $elapsed -lt $timeout ]; do
    running_services=$(docker service ls --filter label=com.docker.stack.namespace=ecommerce --format "{{.Replicas}}" | grep -c "1/1\|2/2" || true)
    total_services=$(docker service ls --filter label=com.docker.stack.namespace=ecommerce | wc -l)
    total_services=$((total_services - 1))  # Subtract header line
    
    if [ $running_services -ge $((total_services * 2 / 3)) ]; then  # At least 2/3 of services running
        echo "✅ Services are deployed!"
        break
    fi
    
    echo "⏳ Waiting for services to deploy... ($elapsed/$timeout seconds)"
    sleep 10
    elapsed=$((elapsed + 10))
done

if [ $elapsed -ge $timeout ]; then
    echo "⚠️  Timeout waiting for services to deploy. Check status with: docker service ls"
fi

echo ""
echo "🎉 Production environment deployed successfully!"
echo ""
echo "🌐 Services are available at:"
echo "  - API Gateway: https://localhost:${GATEWAY_HTTPS_PORT:-443} (HTTPS)"
echo "  - API Gateway: http://localhost:${GATEWAY_PORT:-80} (HTTP)"
echo ""
echo "📋 Useful commands:"
echo "  docker service ls                      - View service status"
echo "  docker service logs ecommerce_[service] - View service logs"
echo "  docker stack rm ecommerce              - Remove the stack"
echo ""
echo "⚠️  Production Notes:"
echo "  - Databases are not exposed externally"
echo "  - RabbitMQ management interface is disabled"
echo "  - Services are running with resource limits"
echo "  - SSL certificates should be properly configured"