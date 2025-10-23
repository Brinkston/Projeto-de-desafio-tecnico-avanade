#!/bin/bash

set -e

echo "🚀 Building E-commerce Microservices Platform..."

# Check if Docker is running
if ! docker info > /dev/null 2>&1; then
    echo "❌ Docker is not running. Please start Docker and try again."
    exit 1
fi

# Check if .NET SDK is installed
if ! command -v dotnet &> /dev/null; then
    echo "❌ .NET SDK is not installed. Please install .NET 8.0 SDK."
    exit 1
fi

# Restore dependencies
echo "📦 Restoring NuGet packages..."
dotnet restore EcommerceMicroservices.sln

# Build the solution
echo "🔨 Building .NET solution..."
dotnet build EcommerceMicroservices.sln --configuration Release --no-restore

# Run tests
echo "🧪 Running tests..."
dotnet test --configuration Release --no-build --verbosity minimal

if [ $? -eq 0 ]; then
    echo "✅ Build and tests successful!"
    echo ""
    echo "📋 Available commands:"
    echo "  ./scripts/start-dev.sh     - Start development environment"
    echo "  ./scripts/start-prod.sh    - Start production environment"
    echo "  ./scripts/stop.sh          - Stop all services"
    echo "  ./scripts/clean.sh         - Clean up containers and volumes"
    echo ""
    echo "🌐 Services will be available at:"
    echo "  - API Gateway: http://localhost:5000"
    echo "  - RabbitMQ Management: http://localhost:15672"
    echo "  - Auth DB: localhost:1433"
    echo "  - Inventory DB: localhost:1434"
    echo "  - Sales DB: localhost:1435"
else
    echo "❌ Build or tests failed!"
    exit 1
fi