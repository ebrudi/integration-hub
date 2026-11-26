$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
Set-IntegrationHubRoot
$docker = Get-IntegrationHubDocker
& $docker compose ps
& $docker compose logs --tail 30 api worker
