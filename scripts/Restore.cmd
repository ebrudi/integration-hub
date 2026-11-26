@echo off
setlocal
cd /d "%~dp0.."
node scripts\restore.mjs %*
exit /b %errorlevel%
