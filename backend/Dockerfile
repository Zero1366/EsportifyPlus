# Compilation de l'API avec .NET 10
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ["Esportify.Api.csproj", "./"]

RUN dotnet restore "Esportify.Api.csproj"

COPY . .

RUN dotnet publish "Esportify.Api.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Image pour exécuter l'API
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DataProtection__KeysPath=/app/data/keys

# Répertoires persistants LiteDB et Data Protection
RUN mkdir -p /app/App_Data/nosql /app/data/keys && \
    chown -R $APP_UID:$APP_UID /app/App_Data /app/data && \
    chmod 700 /app/App_Data/nosql /app/data/keys

USER $APP_UID

COPY --from=build \
    --chown=$APP_UID:$APP_UID \
    /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "Esportify.Api.dll"]