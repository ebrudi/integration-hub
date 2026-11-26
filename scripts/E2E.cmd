@echo off
setlocal
cd /d "%~dp0..\src\integration-hub-web"
set "NODE_PATH=%CD%\node_modules"
if exist "C:\Program Files\Google\Chrome\Application\chrome.exe" set "CHROME_PATH=C:\Program Files\Google\Chrome\Application\chrome.exe"
if not defined CHROME_PATH if exist "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" set "CHROME_PATH=C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
if not defined CHROME_PATH (
 echo No supported installed browser found. Install the Playwright Chromium browser in this project to run browser tests.
 exit /b 1
)
node node_modules\@playwright\test\cli.js test
