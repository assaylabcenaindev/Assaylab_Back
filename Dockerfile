FROM mcr.microsoft.com/dotnet/sdk:11.0.101 AS build
WORKDIR /src
COPY . .
RUN dotnet restore AssayLab.sln

FROM build AS publish
RUN dotnet publish src/AssayLab.Api/AssayLab.Api.csproj -c Release -o /app/api --no-restore /p:UseAppHost=false \
    && dotnet publish src/AssayLab.DatabaseMigrator/AssayLab.DatabaseMigrator.csproj -c Release -o /app/migrator --no-restore /p:UseAppHost=false \
    && dotnet publish src/AssayLab.Provisioning/AssayLab.Provisioning.csproj -c Release -o /app/provisioning --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS runtime-base
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

FROM runtime-base AS api
WORKDIR /app
RUN mkdir -p /data/documentos && chown -R $APP_UID:$APP_UID /data
COPY --from=publish /app/api .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "AssayLab.Api.dll"]

FROM runtime-base AS migrator
WORKDIR /app
COPY --from=publish /app/migrator .
USER $APP_UID
ENTRYPOINT ["dotnet", "AssayLab.DatabaseMigrator.dll"]

FROM runtime-base AS provisioning
WORKDIR /app
COPY --from=publish /app/provisioning .
USER $APP_UID
ENTRYPOINT ["dotnet", "AssayLab.Provisioning.dll"]
