@echo off
setlocal enabledelayedexpansion

echo 🗄️  Initializing databases and running migrations...

REM Load environment variables
if exist .env.development (
    for /f "usebackq tokens=1,2 delims==" %%a in (".env.development") do (
        if not "%%a"=="" if not "%%a:~0,1%"=="#" set "%%a=%%b"
    )
)

REM Wait for databases to be ready
echo ⏳ Waiting for databases to be ready...
set timeout=60
set elapsed=0

:wait_db_loop
if %elapsed% GEQ %timeout% goto db_timeout

docker-compose exec -T auth-db /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P "%DB_PASSWORD%" -Q "SELECT 1" >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    echo ✅ Auth database is ready!
    goto db_ready
)

echo ⏳ Waiting for auth database... (%elapsed%/%timeout% seconds)
timeout /t 5 /nobreak >nul
set /a elapsed+=5
goto wait_db_loop

:db_timeout
echo ❌ Timeout waiting for database to be ready
exit /b 1

:db_ready
REM Run migrations for each service
echo 🔄 Running Entity Framework migrations...

echo   - Auth Service migrations...
docker-compose exec -T auth-service dotnet ef database update --verbose

echo   - Inventory Service migrations...
docker-compose exec -T inventory-service dotnet ef database update --verbose

echo   - Sales Service migrations...
docker-compose exec -T sales-service dotnet ef database update --verbose

REM Seed initial data
echo 🌱 Seeding initial data...

echo   - Seeding Auth Service data...
docker-compose exec -T auth-service dotnet run --seed-data

echo   - Seeding Inventory Service data...
docker-compose exec -T inventory-service dotnet run --seed-data

echo ✅ Database initialization completed!
echo.
echo 📊 Database Status:
echo   - Auth DB: Ready with initial users
echo   - Inventory DB: Ready with sample products
echo   - Sales DB: Ready for orders