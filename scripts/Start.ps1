$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
Set-IntegrationHubRoot
$docker = Get-IntegrationHubDocker
& $docker compose up --build -d --wait --wait-timeout 180
if ($LASTEXITCODE -ne 0) { throw 'Compose startup failed. Run scripts/Status.ps1.' }
Write-Host 'IntegrationHub: http://localhost:4280 | API: http://localhost:5180'
