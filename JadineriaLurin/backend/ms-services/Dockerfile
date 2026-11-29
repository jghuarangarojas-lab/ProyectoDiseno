# syntax=docker/dockerfile:1
# ============================================================================
# ms-services - Microservicio de servicios/proyectos (puerto interno 8006)
# Contexto de build: ./backend
# ============================================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY shared/ shared/
COPY ms-services/ ms-services/

RUN dotnet restore ms-services/src/MsServices.Api/MsServices.Api.csproj
RUN dotnet publish ms-services/src/MsServices.Api/MsServices.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Docker \
    ASPNETCORE_URLS=http://+:8006 \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .
RUN mkdir -p /app/storage && chown -R app:app /app
USER app

EXPOSE 8006
ENTRYPOINT ["dotnet", "MsServices.Api.dll"]
