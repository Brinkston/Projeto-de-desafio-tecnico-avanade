#!/bin/bash

set -e

echo "🗄️  Initializing databases and running migrations..."

# Load environment variables
if [ -f .env.development ]; then
    export $(cat .env.development | grep -v '^#' | xargs)
fi

# Wait for databases to be ready
echo "⏳ Waiting for databases to be ready..."
timeout=60
elapsed=0

while [ $elapsed -lt $timeout ]; do
    if docker-compose exec -T auth-db /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P "${DB_PASSWORD:-YourPassword123!}" -Q "SELECT 1" > /dev/null 2>&1; then
        echo "✅ Auth database is ready!"
        break
    fi
    
    echo "⏳ Waiting for auth database... ($elapsed/$timeout seconds)"
    sleep 5
    elapsed=$((elapsed + 5))
done

# Run migrations for each service
echo "🔄 Running Entity Framework migrations..."

echo "  - Auth Service migrations..."
docker-compose exec -T auth-service dotnet ef database update --verbose

echo "  - Inventory Service migrations..."
docker-compose exec -T inventory-service dotnet ef database update --verbose

echo "  - Sales Service migrations..."
docker-compose exec -T sales-service dotnet ef database update --verbose

# Seed initial data
echo "🌱 Seeding initial data..."

echo "  - Seeding Auth Service data..."
docker-compose exec -T auth-service dotnet run --seed-data

echo "  - Seeding Inventory Service data..."
docker-compose exec -T inventory-service dotnet run --seed-data

echo "✅ Database initialization completed!"
echo ""
echo "📊 Database Status:"
echo "  - Auth DB: Ready with initial users"
echo "  - Inventory DB: Ready with sample products"
echo "  - Sales DB: Ready for orders"