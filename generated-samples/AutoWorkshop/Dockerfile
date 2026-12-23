FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore "AutoWorkshop.slnx"
RUN dotnet publish "src/AutoWorkshop.Api/AutoWorkshop.Api.csproj" -c Release -o /app/publish --no-restore
RUN dotnet publish "src/AutoWorkshop.Migrations/AutoWorkshop.Migrations.csproj" -c Release -o /app/migrations --no-restore

# Updates the database, then exits: docker build --target migrations .
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS migrations
WORKDIR /app
COPY --from=build /app/migrations .
USER $APP_UID
ENTRYPOINT ["dotnet", "AutoWorkshop.Migrations.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
# Non-root (the image's built-in "app" user).
USER $APP_UID
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
  CMD curl -f http://localhost:8080/health/live || exit 1
ENTRYPOINT ["dotnet", "AutoWorkshop.Api.dll"]