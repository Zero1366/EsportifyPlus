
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
    DOTNET_RUNNING_IN_CONTAINER=true

# Dossier de stockage persistant pour LiteDB
RUN mkdir -p /app/data && \
    chown -R $APP_UID:$APP_UID /app/data

USER $APP_UID

COPY --from=build \
    --chown=$APP_UID:$APP_UID \
    /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "Esportify.Api.dll"]
