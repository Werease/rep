FROM node:22-bookworm-slim AS frontend
WORKDIR /src/frontend
COPY frontend/package*.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY backend/Anybyte.Api/Anybyte.Api.csproj backend/Anybyte.Api/
RUN dotnet restore backend/Anybyte.Api/Anybyte.Api.csproj
COPY backend/Anybyte.Api/ backend/Anybyte.Api/
COPY frontend/src/assets/anybyte-logo.svg frontend/src/assets/anybyte-logo.svg
COPY --from=frontend /src/backend/Anybyte.Api/wwwroot/ backend/Anybyte.Api/wwwroot/
RUN dotnet publish backend/Anybyte.Api/Anybyte.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble
WORKDIR /app
COPY --from=build /app/ ./
RUN mkdir -p App_Data/uploads App_Data/keys && chown -R app:app /app
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
ENV Demo__Enabled=false
EXPOSE 8080
ENTRYPOINT ["dotnet", "Anybyte.Api.dll"]
