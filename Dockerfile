# One image: the Angular app is served by the API from wwwroot (same origin, no CORS needed).

# 1. Build the web app
FROM node:24-alpine AS web
WORKDIR /web
COPY frontend/next-level/package.json frontend/next-level/package-lock.json ./
RUN npm ci
COPY frontend/next-level/ ./
RUN npx ng build

# 2. Build the API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY backend/ ./
RUN dotnet publish NextLevel.Api/NextLevel.Api.csproj --configuration Release --output /app

# 3. Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /web/dist/next-level/browser ./wwwroot
RUN mkdir -p /data && chown "$APP_UID" /data
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__Default="Data Source=/data/nextlevel.db"
# Required at runtime: -e Jwt__SigningKey="<at least 32 random characters>"
VOLUME /data
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "NextLevel.Api.dll"]
