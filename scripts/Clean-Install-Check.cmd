@echo off
cd /d "%~dp0.."
node scripts\clean-install-check.mjs
exit /b %errorlevel%
