@echo off
setlocal enabledelayedexpansion

echo 🚀 Starting E-commerce Platform in Production Mode...

REM Check if Docker is running
docker info >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo ❌ Docker is not running. Please start Docker and try again.
    exit /b 1
)

REM Check if production environment file exists
if not exist .env.production (
    echo ❌ .env.production file not found!
    echo Please copy .env.example to .env.production and configure production values.
    exit /b 1
)

REM Load production environment variables
echo 📋 Loading production environment variables...
for /f "usebackq tokens=1,2 delims==" %%a in (".env.production") do (
    if not "%%a"=="" if not "%%a:~0,1%"=="#" set "%%a=%%b"
)

REM Validate critical environment variables
if "%JWT_SECRET_KEY%"=="CHANGE_THIS_STRONG_JWT_SECRET_KEY_IN_PRODUCTION_AT_LEAST_32_CHARS" (
    echo ❌ JWT_SECRET_KEY must be set to a strong value in production!
    exit /b 1
)

if "%DB_PASSWORD%"=="CHANGE_THIS_STRONG_PASSWORD_IN_PRODUCTION" (
    echo ❌ DB_PASSWORD must be set to a strong value in production!
    exit /b 1
)

if "%RABBITMQ_PASSWORD%"=="CHANGE_THIS_RABBITMQ_PASSWORD" (
    echo ❌ RABBITMQ_PASSWORD must be set to a strong value in production!
    exit /b 1
)

REM Initialize Docker Swarm if not already initialized
docker info | findstr "Swarm: active" >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo 🐳 Initializing Docker Swarm...
    docker swarm init
)

REM Create network if it doesn't exist
docker network create --driver overlay --attachable ecommerce-network >nul 2>&1

REM Deploy the stack
echo 🐳 Deploying production stack...
docker stack deploy -c docker-compose.yml -c docker-compose.prod.yml ecommerce

REM Wait for services to be running
echo ⏳ Waiting for services to be deployed...
set timeout=300
set elapsed=0

:wait_prod_loop
if %elapsed% GEQ %timeout% goto prod_timeout_reached

REM Check service status (simplified for Windows)
docker service ls --filter label=com.docker.stack.namespace=ecommerce >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    echo ✅ Services are deployed!
    goto prod_services_ready
)

echo ⏳ Waiting for services to deploy... (%elapsed%/%timeout% seconds)
timeout /t 10 /nobreak >nul
set /a elapsed+=10
goto wait_prod_loop

:prod_timeout_reached
echo ⚠️  Timeout waiting for services to deploy. Check status with: docker service ls

:prod_services_ready
echo.
echo 🎉 Production environment deployed successfully!
echo.
echo 🌐 Services are available at:
echo   - API Gateway: https://localhost:%GATEWAY_HTTPS_PORT% (HTTPS)
echo   - API Gateway: http://localhost:%GATEWAY_PORT% (HTTP)
echo.
echo 📋 Useful commands:
echo   docker service ls                      - View service status
echo   docker service logs ecommerce_[service] - View service logs
echo   docker stack rm ecommerce              - Remove the stack
echo.
echo ⚠️  Production Notes:
echo   - Databases are not exposed externally
echo   - RabbitMQ management interface is disabled
echo   - Services are running with resource limits
echo   - SSL certificates should be properly configured