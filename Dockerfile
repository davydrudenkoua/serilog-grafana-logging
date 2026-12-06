# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Restore first, from project files only, so the package layer is cached until a csproj changes.
COPY --parents */*.csproj ./
RUN dotnet restore LoggingDemo.WebApi/LoggingDemo.WebApi.csproj

COPY . .
RUN dotnet publish LoggingDemo.WebApi/LoggingDemo.WebApi.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
EXPOSE 8080
USER $APP_UID
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "LoggingDemo.WebApi.dll"]
