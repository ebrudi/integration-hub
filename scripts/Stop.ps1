$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
Set-IntegrationHubRoot
$docker = Get-IntegrationHubDocker
& $docker compose down
if ($LASTEXITCODE -ne 0) { throw 'Compose stop failed.' }
