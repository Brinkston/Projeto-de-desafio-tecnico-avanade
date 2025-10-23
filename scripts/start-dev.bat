@echo off
setlocal enabledelayedexpansion

echo 🚀 Starting E-commerce Platform in Development Mode...

REM Check if Docker is running
docker info >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo ❌ Docker is not running. Please start Docker and try again.
    exit /b 1
)

REM Load development environment variables
if exist .env.development (
    echo 📋 Loading development environment variables...
    for /f "usebackq tokens=1,2 delims==" %%a in (".env.development") do (
        if not "%%a"=="" if not "%%a:~0,1%"=="#" set "%%a=%%b"
    )
) else (
    echo ⚠️  .env.development not found, using defaults...
)

REM Create network if it doesn't exist
docker network create ecommerce-network >nul 2>&1

REM Start the platform
echo 🐳 Starting Docker containers...
docker-compose --env-file .env.development up --build -d

REM Wait for services to be healthy
echo ⏳ Waiting for services to be healthy...
set timeout=300
set elapsed=0

:wait_loop
if %elapsed% GEQ %timeout% goto timeout_reached

docker-compose ps | findstr "Up (healthy)" >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    echo ✅ Services are healthy!
    goto services_ready
)

echo ⏳ Waiting for services to start... (%elapsed%/%timeout% seconds)
timeout /t 10 /nobreak >nul
set /a elapsed+=10
goto wait_loop

:timeout_reached
echo ⚠️  Timeout waiting for services to be healthy. Check logs with: docker-compose logs

:services_ready
REM Run database migrations and seeding
echo 🗄️  Running database migrations and seeding...
docker-compose exec -T auth-service dotnet ef database update 2>nul || echo ⚠️  Auth service migration failed
docker-compose exec -T inventory-service dotnet ef database update 2>nul || echo ⚠️  Inventory service migration failed
docker-compose exec -T sales-service dotnet ef database update 2>nul || echo ⚠️  Sales service migration failed

echo.
echo 🎉 Development environment started successfully!
echo.
echo 🌐 Services are available at:
echo   - API Gateway: http://localhost:%GATEWAY_PORT%
echo   - RabbitMQ Management: http://localhost:%RABBITMQ_MANAGEMENT_PORT%
echo   - Auth Database: localhost:%AUTH_DB_PORT%
echo   - Inventory Database: localhost:%INVENTORY_DB_PORT%
echo   - Sales Database: localhost:%SALES_DB_PORT%
echo.
echo 📋 Useful commands:
echo   docker-compose logs -f [service-name]  - View logs
echo   docker-compose ps                      - View service status
echo   scripts\stop.bat                       - Stop all services
echo.
echo 🔐 Default credentials:
echo   - RabbitMQ: guest/guest
echo   - Databases: sa/%DB_PASSWORD%