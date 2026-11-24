# syntax=docker/dockerfile:1
# ============================================================================
# API Gateway (YARP) - único punto de entrada HTTP/REST y WebSockets
# Puerto interno y externo: 5000
# Contexto de build: ./backend
# ============================================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY api-gateway/ api-gateway/

RUN dotnet restore api-gateway/ApiGateway.csproj
RUN dotnet publish api-gateway/ApiGateway.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Docker \
    ASPNETCORE_URLS=http://+:5000 \
    DOTNET_RUNNING_IN_CONTAINER=true

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .
RUN chown -R app:app /app
USER app

EXPOSE 5000
ENTRYPOINT ["dotnet", "ApiGateway.dll"]
