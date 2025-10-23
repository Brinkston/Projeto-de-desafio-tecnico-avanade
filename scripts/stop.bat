@echo off

echo 🛑 Stopping E-commerce Platform...

REM Check if running in swarm mode (production)
docker info | findstr "Swarm: active" >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    docker stack ls | findstr "ecommerce" >nul 2>&1
    if %ERRORLEVEL% EQU 0 (
        echo 🐳 Removing production stack...
        docker stack rm ecommerce
        
        echo ⏳ Waiting for stack to be removed...
        :wait_remove
        docker stack ls | findstr "ecommerce" >nul 2>&1
        if %ERRORLEVEL% EQU 0 (
            timeout /t 2 /nobreak >nul
            goto wait_remove
        )
        
        echo ✅ Production stack removed successfully!
        goto cleanup_info
    )
)

REM Development mode - use docker-compose
echo 🐳 Stopping development containers...
docker-compose down

echo ✅ Development containers stopped successfully!

:cleanup_info
echo.
echo 📋 Additional cleanup options:
echo   scripts\clean.bat   - Remove all containers, images, and volumes
echo   docker system prune - Clean up unused Docker resources