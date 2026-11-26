@echo off
setlocal
cd /d "%~dp0.."
where docker >nul 2>&1
if errorlevel 1 set "PATH=C:\Program Files\Docker\Docker\resources\bin;%PATH%"
dotnet test IntegrationHub.slnx --configuration Release
if errorlevel 1 exit /b 1
if not exist artifacts\npm-cache mkdir artifacts\npm-cache
docker run --rm --mount "type=bind,source=%CD%\src\integration-hub-web,target=/app" --mount "type=bind,source=%CD%\artifacts\npm-cache,target=/root/.npm" -w /app node:22.22.0-alpine sh -c "npm ci && npm run build && npm test"
if errorlevel 1 exit /b 1
node scripts\smoke.mjs
if errorlevel 1 exit /b 1
node scripts\phase2-smoke.mjs
if errorlevel 1 exit /b 1
node scripts\phase3-smoke.mjs
if errorlevel 1 exit /b 1
docker compose exec -T erp-mock python - < tests\erp-mock\test_http.py
