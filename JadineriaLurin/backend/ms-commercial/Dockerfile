# syntax=docker/dockerfile:1
# ============================================================================
# ms-commercial - Microservicio comercial / POS (puerto interno 8005)
# Contexto de build: ./backend
# ============================================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY shared/ shared/
COPY ms-commercial/ ms-commercial/

RUN dotnet restore ms-commercial/MsCommercial.Api/MsCommercial.Api.csproj
RUN dotnet publish ms-commercial/MsCommercial.Api/MsCommercial.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Docker \
    ASPNETCORE_URLS=http://+:8005 \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .
RUN mkdir -p /app/storage && chown -R app:app /app
USER app

EXPOSE 8005
ENTRYPOINT ["dotnet", "MsCommercial.Api.dll"]
