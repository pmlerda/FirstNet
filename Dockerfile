FROM node:26-bookworm-slim AS frontend
WORKDIR /src/frontend
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS backend
WORKDIR /src
COPY backend/src/ ./backend/src/
COPY VERSION ./VERSION
ARG RENDER_GIT_COMMIT=unknown
RUN dotnet publish backend/src/FirstNet.Api/FirstNet.Api.csproj -c Release -o /app/publish \
    -p:UseAppHost=false -p:Version="$(cat VERSION)" -p:SourceRevisionId="$RENDER_GIT_COMMIT"

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_HTTP_PORTS=8080
COPY --from=backend /app/publish/ ./
COPY --from=frontend /src/frontend/dist/ ./wwwroot/
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "FirstNet.Api.dll"]
