$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
Set-IntegrationHubRoot
$docker = Get-IntegrationHubDocker
& dotnet test IntegrationHub.slnx --configuration Release
if ($LASTEXITCODE -ne 0) { throw 'Backend tests failed.' }
$frontendPath = Join-Path (Get-Location) 'src/integration-hub-web'
& $docker run --rm --mount "type=bind,source=$frontendPath,target=/app" -w /app node:22.22.0-alpine sh -c 'npm ci && npm run build && npm test'
if ($LASTEXITCODE -ne 0) { throw 'Frontend build/tests failed.' }
& "$PSScriptRoot/Smoke.ps1"
& node "$PSScriptRoot/phase2-smoke.mjs"
if ($LASTEXITCODE -ne 0) { throw 'Phase II integration smoke failed.' }
& node "$PSScriptRoot/phase3-smoke.mjs"
if ($LASTEXITCODE -ne 0) { throw 'Phase III integration smoke failed.' }

Get-Content tests/erp-mock/test_http.py -Raw | & $docker compose exec -T erp-mock python -
if ($LASTEXITCODE -ne 0) { throw 'ERP runtime tests failed.' }
