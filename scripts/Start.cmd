@echo off
setlocal
cd /d "%~dp0.."
where docker >nul 2>&1
if errorlevel 1 set "PATH=C:\Program Files\Docker\Docker\resources\bin;%PATH%"
docker compose up --build -d --wait --wait-timeout 240
if errorlevel 1 exit /b 1
echo IntegrationHub: http://localhost:4280 API: http://localhost:5180
