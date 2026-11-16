# syntax=docker/dockerfile:1
# ============================================================================
# ms-inventory - Microservicio de inventario (puerto interno 8002)
# Contexto de build: ./backend
# ============================================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY shared/ shared/
COPY ms-inventory/ ms-inventory/

RUN dotnet restore ms-inventory/src/MsInventory.Api/MsInventory.Api.csproj
RUN dotnet publish ms-inventory/src/MsInventory.Api/MsInventory.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Docker \
    ASPNETCORE_URLS=http://+:8002 \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .
RUN mkdir -p /app/storage && chown -R app:app /app
USER app

EXPOSE 8002
ENTRYPOINT ["dotnet", "MsInventory.Api.dll"]
