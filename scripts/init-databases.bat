@echo off
echo Initializing databases for E-commerce Microservices...

echo.
echo Starting database containers...
docker-compose -f docker-compose.dev.yml up -d auth-db inventory-db sales-db

echo.
echo Waiting for databases to be ready...
timeout /t 30 /nobreak > nul

echo.
echo Applying AuthService migrations...
dotnet ef database update --project src\Services\AuthService --connection "Server=localhost,1433;Database=AuthDB;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;"
if %ERRORLEVEL% NEQ 0 (
    echo Failed to apply AuthService migrations
    exit /b 1
)

echo.
echo Applying InventoryService migrations...
dotnet ef database update --project src\Services\InventoryService --connection "Server=localhost,1434;Database=InventoryDB;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;"
if %ERRORLEVEL% NEQ 0 (
    echo Failed to apply InventoryService migrations
    exit /b 1
)

echo.
echo Applying SalesService migrations...
dotnet ef database update --project src\Services\SalesService --connection "Server=localhost,1435;Database=SalesDB;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;"
if %ERRORLEVEL% NEQ 0 (
    echo Failed to apply SalesService migrations
    exit /b 1
)

echo.
echo Database initialization completed successfully!
echo.
echo You can now start the services with:
echo   docker-compose up