# Use the official .NET 8 runtime as base image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Use the official .NET 8 SDK for building
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution file
COPY ["EcommerceMicroservices.sln", "."]

# Copy project files
COPY ["src/Services/SalesService/SalesService.csproj", "src/Services/SalesService/"]
COPY ["src/Shared/Shared.Models/Shared.Models.csproj", "src/Shared/Shared.Models/"]
COPY ["src/Shared/Shared.Messaging/Shared.Messaging.csproj", "src/Shared/Shared.Messaging/"]
COPY ["src/Shared/Shared.Authentication/Shared.Authentication.csproj", "src/Shared/Shared.Authentication/"]

# Restore dependencies
RUN dotnet restore "src/Services/SalesService/SalesService.csproj"

# Copy all source code
COPY . .

# Build the application
WORKDIR "/src/src/Services/SalesService"
RUN dotnet build "SalesService.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "SalesService.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final stage
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SalesService.dll"]