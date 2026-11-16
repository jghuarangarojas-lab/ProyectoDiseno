# syntax=docker/dockerfile:1
# ============================================================================
# ms-iot - Microservicio de monitoreo IoT (puerto interno 8003)
# Contexto de build: ./backend
# ============================================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY shared/ shared/
COPY ms-iot-monitoring/ ms-iot-monitoring/

RUN dotnet restore ms-iot-monitoring/Iot.Api/Iot.Api.csproj
RUN dotnet publish ms-iot-monitoring/Iot.Api/Iot.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Docker \
    ASPNETCORE_URLS=http://+:8003 \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .
RUN chown -R app:app /app
USER app

EXPOSE 8003
ENTRYPOINT ["dotnet", "Iot.Api.dll"]
