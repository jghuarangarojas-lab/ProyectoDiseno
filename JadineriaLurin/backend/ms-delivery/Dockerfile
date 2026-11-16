# syntax=docker/dockerfile:1
# ============================================================================
# ms-delivery - Microservicio de despachos (puerto interno 8007)
# Contexto de build: ./backend
# ============================================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY shared/ shared/
COPY ms-delivery/ ms-delivery/

RUN dotnet restore ms-delivery/src/MsDelivery.Api/MsDelivery.Api.csproj
RUN dotnet publish ms-delivery/src/MsDelivery.Api/MsDelivery.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Docker \
    ASPNETCORE_URLS=http://+:8007 \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .
RUN mkdir -p /app/storage && chown -R app:app /app
USER app

EXPOSE 8007
ENTRYPOINT ["dotnet", "MsDelivery.Api.dll"]
