# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the dependency layer is cached between source changes.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/StockFlow.Domain/StockFlow.Domain.csproj src/StockFlow.Domain/
COPY src/StockFlow.Application/StockFlow.Application.csproj src/StockFlow.Application/
COPY src/StockFlow.Infrastructure/StockFlow.Infrastructure.csproj src/StockFlow.Infrastructure/
COPY src/StockFlow.Api/StockFlow.Api.csproj src/StockFlow.Api/
RUN dotnet restore src/StockFlow.Api/StockFlow.Api.csproj

COPY src/ src/
RUN dotnet publish src/StockFlow.Api/StockFlow.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__Sqlite="Data Source=/app/data/stockflow.db"

# APP_UID is the non-root "app" user that ships with the official .NET images.
RUN mkdir -p /app/data && chown "$APP_UID" /app/data
COPY --from=build /app/publish .

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "StockFlow.Api.dll"]
