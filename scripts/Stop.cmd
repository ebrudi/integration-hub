@echo off
setlocal
cd /d "%~dp0.."
where docker >nul 2>&1
if errorlevel 1 set "PATH=C:\Program Files\Docker\Docker\resources\bin;%PATH%"
docker compose down
