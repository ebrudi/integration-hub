param([string]$BaseUrl='http://localhost:5180', [ValidateRange(5,50)][int]$Requests=20)
$ErrorActionPreference='Stop'
$password=if($env:DEMO_PASSWORD){$env:DEMO_PASSWORD}else{'IntegrationHub!2026_Local'}
$login=Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/auth/login" -ContentType 'application/json' -Body (@{username='admin';password=$password}|ConvertTo-Json)
$headers=@{Authorization="Bearer $($login.token)"}
$times=@()
for($i=0;$i -lt $Requests;$i++){
    $timer=[System.Diagnostics.Stopwatch]::StartNew()
    $null=Invoke-RestMethod -Uri "$BaseUrl/api/dashboard" -Headers $headers
    $timer.Stop()
    $times+=$timer.Elapsed.TotalMilliseconds
}
$ordered=@($times|Sort-Object)
[pscustomobject]@{
    Scenario='Sequential authenticated dashboard reads against local synthetic dataset'
    Requests=$Requests
    MeanMs=[math]::Round(($times|Measure-Object -Average).Average,2)
    P95Ms=[math]::Round($ordered[[math]::Ceiling($Requests*0.95)-1],2)
    MaxMs=[math]::Round($ordered[-1],2)
    Limitation='Smoke baseline only; not a capacity or production load benchmark'
}|Format-List
