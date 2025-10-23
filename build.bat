@echo off
setlocal enabledelayedexpansion

echo 🚀 Building E-commerce Microservices Platform...

REM Check if Docker is running
docker info >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo ❌ Docker is not running. Please start Docker and try again.
    exit /b 1
)

REM Check if .NET SDK is installed
dotnet --version >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo ❌ .NET SDK is not installed. Please install .NET 8.0 SDK.
    exit /b 1
)

REM Restore dependencies
echo 📦 Restoring NuGet packages...
dotnet restore EcommerceMicroservices.sln

REM Build the solution
echo 🔨 Building .NET solution...
dotnet build EcommerceMicroservices.sln --configuration Release --no-restore

REM Run tests
echo 🧪 Running tests...
dotnet test --configuration Release --no-build --verbosity minimal

if %ERRORLEVEL% EQU 0 (
    echo ✅ Build and tests successful!
    echo.
    echo 📋 Available commands:
    echo   scripts\start-dev.bat     - Start development environment
    echo   scripts\start-prod.bat    - Start production environment
    echo   scripts\stop.bat          - Stop all services
    echo   scripts\clean.bat         - Clean up containers and volumes
    echo.
    echo 🌐 Services will be available at:
    echo   - API Gateway: http://localhost:5000
    echo   - RabbitMQ Management: http://localhost:15672
    echo   - Auth DB: localhost:1433
    echo   - Inventory DB: localhost:1434
    echo   - Sales DB: localhost:1435
) else (
    echo ❌ Build or tests failed!
    exit /b 1
)