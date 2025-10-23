@echo off

echo 🧹 Cleaning up E-commerce Platform resources...

REM Stop all services first
call scripts\stop.bat

echo.
echo 🗑️  Removing containers, images, and volumes...

REM Remove containers
echo Removing containers...
docker-compose down --remove-orphans

REM Remove images (Windows version)
echo Removing images...
for /f "tokens=3" %%i in ('docker images ^| findstr /R "ecommerce api-gateway auth-service inventory-service sales-service"') do (
    docker rmi -f %%i 2>nul
)

REM Remove volumes
echo Removing volumes...
for /f "tokens=2" %%i in ('docker volume ls ^| findstr /R "auth_data inventory_data sales_data rabbitmq_data"') do (
    docker volume rm %%i 2>nul
)

REM Remove network
echo Removing network...
docker network rm ecommerce-network >nul 2>&1

REM Clean up unused resources
echo Cleaning up unused Docker resources...
docker system prune -f

echo.
echo ✅ Cleanup completed!
echo.
echo ⚠️  Note: This removed all project containers, images, and data volumes.
echo You will need to rebuild and restart to use the platform again.