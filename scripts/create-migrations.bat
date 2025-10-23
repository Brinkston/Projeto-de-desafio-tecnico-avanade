@echo off
echo Creating Entity Framework migrations for all services...

echo.
echo Creating AuthService migration...
cd src\Services\AuthService
dotnet ef migrations add InitialCreate --output-dir Migrations
if %ERRORLEVEL% NEQ 0 (
    echo Failed to create AuthService migration
    exit /b 1
)

echo.
echo Creating InventoryService migration...
cd ..\InventoryService
dotnet ef migrations add InitialCreate --output-dir Migrations
if %ERRORLEVEL% NEQ 0 (
    echo Failed to create InventoryService migration
    exit /b 1
)

echo.
echo Creating SalesService migration...
cd ..\SalesService
dotnet ef migrations add InitialCreate --output-dir Migrations
if %ERRORLEVEL% NEQ 0 (
    echo Failed to create SalesService migration
    exit /b 1
)

cd ..\..\..
echo.
echo All migrations created successfully!
echo.
echo To apply migrations, run:
echo   docker-compose up -d auth-db inventory-db sales-db
echo   dotnet ef database update --project src\Services\AuthService
echo   dotnet ef database update --project src\Services\InventoryService  
echo   dotnet ef database update --project src\Services\SalesService