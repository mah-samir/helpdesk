# One image for the live demo: the API serves the built Angular app, so the whole thing runs as a
# single web service (see render.yaml and docs/deploy.md). For local work, docker-compose.yml runs
# the API and an nginx front end as separate containers instead.

# 1. Angular
FROM node:22-alpine AS client
WORKDIR /client
COPY client/package.json client/package-lock.json ./
RUN npm ci
COPY client/ ./
RUN npx ng build --configuration production

# 2. API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY src/Helpdesk.Domain/Helpdesk.Domain.csproj src/Helpdesk.Domain/
COPY src/Helpdesk.Application/Helpdesk.Application.csproj src/Helpdesk.Application/
COPY src/Helpdesk.Infrastructure/Helpdesk.Infrastructure.csproj src/Helpdesk.Infrastructure/
COPY src/Helpdesk.Api/Helpdesk.Api.csproj src/Helpdesk.Api/
RUN dotnet restore src/Helpdesk.Api/Helpdesk.Api.csproj
COPY src/ src/
RUN dotnet publish src/Helpdesk.Api/Helpdesk.Api.csproj -c Release -o /app/publish --no-restore

# 3. Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
# ICU is needed for Arabic culture data (the image ships with it; keep globalization on).
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
COPY --from=api /app/publish .
COPY --from=client /client/dist/client/browser ./wwwroot
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Helpdesk.Api.dll"]
