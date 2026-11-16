# syntax=docker/dockerfile:1
# ============================================================================
# ms-irrigation - Microservicio de riego (puerto interno 8004)
# Contexto de build: ./backend
# ============================================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY shared/ shared/
COPY ms-irrigation/ ms-irrigation/

RUN dotnet restore ms-irrigation/Irrigation.Api/Irrigation.Api.csproj
RUN dotnet publish ms-irrigation/Irrigation.Api/Irrigation.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Docker \
    ASPNETCORE_URLS=http://+:8004 \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .
RUN chown -R app:app /app
USER app

EXPOSE 8004
ENTRYPOINT ["dotnet", "Irrigation.Api.dll"]
