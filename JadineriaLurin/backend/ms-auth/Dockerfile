# syntax=docker/dockerfile:1
# ============================================================================
# ms-auth - Microservicio de autenticación (puerto interno 8001)
# Contexto de build: ./backend
# ============================================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY shared/ shared/
COPY ms-auth/ ms-auth/

RUN dotnet restore ms-auth/Auth.Api/Auth.Api.csproj
RUN dotnet publish ms-auth/Auth.Api/Auth.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Docker \
    ASPNETCORE_URLS=http://+:8001 \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .
RUN chown -R app:app /app
USER app

EXPOSE 8001
ENTRYPOINT ["dotnet", "Auth.Api.dll"]
