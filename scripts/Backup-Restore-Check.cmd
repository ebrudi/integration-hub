@echo off
setlocal
cd /d "%~dp0.."
node --test tests\backup\backup.test.mjs
if errorlevel 1 exit /b 1
node scripts\backup-restore-check.mjs
exit /b %errorlevel%
