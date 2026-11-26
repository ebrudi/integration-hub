$ErrorActionPreference='Stop'
. "$PSScriptRoot/Common.ps1"
Set-IntegrationHubRoot
$raw=& dotnet list IntegrationHub.slnx package --vulnerable --include-transitive --format json --no-restore
if($LASTEXITCODE -ne 0){throw 'NuGet vulnerability audit command failed.'}
$report=($raw -join [Environment]::NewLine)|ConvertFrom-Json
$findings=@()
foreach($project in $report.projects){
    foreach($framework in $project.frameworks){
        foreach($package in @($framework.topLevelPackages)+@($framework.transitivePackages)){
            foreach($vulnerability in $package.vulnerabilities){
                $findings += [pscustomobject]@{Project=$project.path;Package=$package.id;Version=$package.resolvedVersion;Severity=$vulnerability.severity;Advisory=$vulnerability.advisoryurl}
            }
        }
    }
}
New-Item -ItemType Directory -Force artifacts | Out-Null
[IO.File]::WriteAllText((Join-Path (Get-Location) 'artifacts/nuget-vulnerabilities.json'),($raw -join [Environment]::NewLine),[Text.UTF8Encoding]::new($false))
if($findings.Count){$findings|Format-Table -AutoSize;throw "$($findings.Count) NuGet vulnerability findings require review."}
Write-Host 'PASS: configured NuGet sources reported no known vulnerable packages in the restored solution graph.'
Write-Host 'This does not scan container OS packages or establish absence of unknown vulnerabilities.'
