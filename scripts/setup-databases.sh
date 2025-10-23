#!/bin/bash
echo "========================================"
echo "E-commerce Microservices Database Setup"
echo "========================================"

echo ""
echo "This script will:"
echo "1. Create Entity Framework migrations for all services"
echo "2. Start database containers"
echo "3. Apply migrations and seed data"
echo ""

read -p "Continue? (y/n): " continue
if [[ ! "$continue" =~ ^[Yy]$ ]]; then
    echo "Setup cancelled."
    exit 0
fi

echo ""
echo "Step 1: Creating Entity Framework migrations..."
echo "==============================================="

echo ""
echo "Creating AuthService migration..."
cd src/Services/AuthService
dotnet ef migrations add InitialCreate --output-dir Migrations --force
if [ $? -ne 0 ]; then
    echo "ERROR: Failed to create AuthService migration"
    cd ../../..
    exit 1
fi

echo ""
echo "Creating InventoryService migration..."
cd ../InventoryService
dotnet ef migrations add InitialCreate --output-dir Migrations --force
if [ $? -ne 0 ]; then
    echo "ERROR: Failed to create InventoryService migration"
    cd ../../..
    exit 1
fi

echo ""
echo "Creating SalesService migration..."
cd ../SalesService
dotnet ef migrations add InitialCreate --output-dir Migrations --force
if [ $? -ne 0 ]; then
    echo "ERROR: Failed to create SalesService migration"
    cd ../../..
    exit 1
fi

cd ../../..

echo ""
echo "Step 2: Starting database containers..."
echo "======================================"
docker-compose -f docker-compose.dev.yml up -d auth-db inventory-db sales-db rabbitmq

echo ""
echo "Waiting for databases to be ready (60 seconds)..."
sleep 60

echo ""
echo "Step 3: Applying migrations and seeding data..."
echo "=============================================="

echo ""
echo "Applying AuthService migrations..."
dotnet ef database update --project src/Services/AuthService --connection "Server=localhost,1433;Database=AuthDB;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;"
if [ $? -ne 0 ]; then
    echo "ERROR: Failed to apply AuthService migrations"
    exit 1
fi

echo ""
echo "Applying InventoryService migrations..."
dotnet ef database update --project src/Services/InventoryService --connection "Server=localhost,1434;Database=InventoryDB;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;"
if [ $? -ne 0 ]; then
    echo "ERROR: Failed to apply InventoryService migrations"
    exit 1
fi

echo ""
echo "Applying SalesService migrations..."
dotnet ef database update --project src/Services/SalesService --connection "Server=localhost,1435;Database=SalesDB;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;"
if [ $? -ne 0 ]; then
    echo "ERROR: Failed to apply SalesService migrations"
    exit 1
fi

echo ""
echo "========================================"
echo "Database setup completed successfully!"
echo "========================================"
echo ""
echo "Databases are now ready with:"
echo "- Schema migrations applied"
echo "- Initial seed data loaded"
echo "- Health checks configured"
echo ""
echo "You can now start the full application with:"
echo "  docker-compose up"
echo ""
echo "Or start individual services for development:"
echo "  dotnet run --project src/Services/AuthService"
echo "  dotnet run --project src/Services/InventoryService"
echo "  dotnet run --project src/Services/SalesService"
echo ""
echo "Health check endpoints:"
echo "- Auth Service: http://localhost:5003/health"
echo "- Inventory Service: http://localhost:5001/health"
echo "- Sales Service: http://localhost:5002/health"