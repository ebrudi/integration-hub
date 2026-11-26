function Get-IntegrationHubDocker {
    $command = Get-Command docker -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    $installed = 'C:\Program Files\Docker\Docker\resources\bin\docker.exe'
    if (Test-Path -LiteralPath $installed) {
        $env:PATH = (Split-Path $installed) + ';' + $env:PATH
        return $installed
    }
    throw 'Docker Desktop is required; docker executable was not found.'
}
function Set-IntegrationHubRoot {
    Set-Location (Split-Path $PSScriptRoot)
}
