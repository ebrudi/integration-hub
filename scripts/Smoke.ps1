param([string]$BaseUrl = 'http://localhost:5180')
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
Set-IntegrationHubRoot
function Assert($condition, [string]$message) {
    if (-not $condition) { throw "FAIL: $message" }
    Write-Host "PASS: $message"
}
function Call-Api([string]$method, [string]$path, $body = $null, $headers = @{}) {
    $args = @{ Method=$method; Uri="$BaseUrl$path"; Headers=$headers }
    if ($null -ne $body) {
        $args.ContentType = 'application/json; charset=utf-8'
        $args.Body = [System.Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Depth 64 -Compress))
    }
    Invoke-RestMethod @args
}
function Assert-HttpStatus([string]$method, [string]$path, $body, $headers, [int]$expected) {
    try { Call-Api $method $path $body $headers | Out-Null; throw 'Request unexpectedly succeeded.' }
    catch {
        $response = $_.Exception.Response
        if ($null -eq $response) { throw }
        Assert ([int]$response.StatusCode -eq $expected) "$method $path returns $expected"
    }
}
$health = Call-Api GET '/health'
Assert ($health.status -eq 'Healthy') 'API and PostgreSQL readiness'
Assert-HttpStatus GET '/api/dashboard' $null @{} 401
$password = if ($env:DEMO_PASSWORD) { $env:DEMO_PASSWORD } else { 'IntegrationHub!2026_Local' }
Assert-HttpStatus POST '/api/auth/login' @{username='admin';password='incorrect'} @{} 401
$login = Call-Api POST '/api/auth/login' @{username='admin';password=$password}
$auth = @{Authorization="Bearer $($login.token)"}
Assert ($login.role -eq 'Admin') 'Admin development login'
Assert-HttpStatus POST '/api/mappings' @{name='Invalid null rules';rules=$null} $auth 400
Assert-HttpStatus POST '/api/mappings/preview' @{payload='{}';sourceFormat='JSON';rules=@(@{target='x';operation='eval'})} $auth 400
$viewer = Call-Api POST '/api/auth/login' @{username='viewer';password=$password}
$viewerAuth = @{Authorization="Bearer $($viewer.token)"}
Assert-HttpStatus POST '/api/messages' @{source='test';target='test';sourceFormat='JSON';targetFormat='XML';payload='{}'} $viewerAuth 403
$before = Call-Api GET '/api/dashboard' $null $auth
$key = 'smoke-' + [guid]::NewGuid().ToString('N')
$xml = Get-Content samples/xml/order.xml -Raw
$xmlBody = @{source='Synthetic supplier';target='Local ERP';sourceFormat='XML';targetFormat='JSON';payload=$xml;idempotencyKey=$key;sendToErp=$true}
$order = Call-Api POST '/api/messages' $xmlBody $auth
Assert ($order.status -eq 'Successful') 'XML order transformed and delivered to ERP'
$duplicate = Call-Api POST '/api/messages' $xmlBody $auth
Assert ($duplicate.id -eq $order.id) 'Idempotency prevents duplicate message creation'
$csvFile = Get-ChildItem samples/csv -Filter '*.csv' | Select-Object -First 1
$csv = Call-Api POST '/api/messages' @{source='Synthetic CRM';target='Customer API';sourceFormat='CSV';targetFormat='JSON';payload=(Get-Content $csvFile.FullName -Raw)} $auth
Assert ($csv.status -eq 'Successful') 'Quoted CSV including Unicode parsed to JSON'
Assert ((@($csv.output | ConvertFrom-Json)).Count -eq 3) 'CSV produces three customer rows'
$jsonFile = Get-ChildItem samples/json -Filter '*product*' | Select-Object -First 1
$product = Call-Api POST '/api/messages' @{source='Synthetic PIM';target='Catalog';sourceFormat='JSON';targetFormat='XML';payload=(Get-Content $jsonFile.FullName -Raw)} $auth
Assert ($product.status -eq 'Successful') 'JSON product data transformed to XML'
$null = [xml]$product.output
$failed = Call-Api POST '/api/messages' @{source='Malformed demo';target='Error queue';sourceFormat='XML';targetFormat='JSON';payload='<invalid>'} $auth
Assert ($failed.status -eq 'Failed') 'Malformed XML is persisted as failure'
$retry = Call-Api POST "/api/messages/$($failed.id)/retry" @{payload='<Corrected><Id>DEMO-REPAIRED</Id></Corrected>'} $auth
Assert ($retry.status -eq 'Successful' -and $retry.attempts -eq 2) 'Authorized corrected retry succeeds with recorded attempt'
$rules = @(@{source='Order.Id';target='erp.orderId';operation='copy';required=$true},@{source=$null;target='erp.currency';operation='constant';value='TRY';required=$true})
$preview = Call-Api POST '/api/mappings/preview' @{payload='{"Order":{"Id":"SYN-42"}}';sourceFormat='JSON';rules=$rules} $auth
$mapped = $preview.output | ConvertFrom-Json
Assert ($mapped.erp.orderId -eq 'SYN-42' -and $mapped.erp.currency -eq 'TRY') 'Constrained nested mapping preview'
$name = "Smoke mapping $key"
$mapping = Call-Api POST '/api/mappings' @{name=$name;rules=$rules} $auth
$mapping2 = Call-Api POST '/api/mappings' @{name=$name;rules=$rules} $auth
Assert ($mapping.version -eq 1 -and $mapping2.version -eq 2 -and $mapping.id -ne $mapping2.id) 'Immutable mapping versions persist'
$mappedMessage = Call-Api POST '/api/messages' @{source='Mapping source';target='Mapping destination';sourceFormat='JSON';targetFormat='JSON';payload='{"Order":{"Id":"SYN-42"}}';mappingId=$mapping.id} $auth
Assert ($mappedMessage.status -eq 'Successful') 'Saved mapping executes in message processing'
$xxe = Call-Api POST '/api/messages' @{source='Security fixture';target='Reject';sourceFormat='XML';targetFormat='JSON';payload='<!DOCTYPE foo [<!ENTITY xxe SYSTEM "file:///etc/passwd">]><foo>&xxe;</foo>'} $auth
Assert ($xxe.status -eq 'Failed' -and $xxe.output -notmatch 'root:') 'DTD and external entities rejected'
$detail = Call-Api GET "/api/messages/$($failed.id)" $null $auth
Assert ($detail.history.Count -ge 5) 'Message lifecycle history persisted'
$list = Call-Api GET '/api/messages?page=1&pageSize=2&status=Successful' $null $auth
Assert ($list.items.Count -le 2 -and $list.total -gt 0) 'Monitor filtering and pagination'
$after = Call-Api GET '/api/dashboard' $null $auth
Assert ($after.total -ge $before.total + 6 -and $after.daily.Count -eq 7) 'Dashboard counts and seven-day chart use stored messages'
$audit = Call-Api GET '/api/audit' $null $auth
Assert ($audit.Count -gt 0) 'Audit trail records operational actions'
$docker = Get-IntegrationHubDocker
$receipts = & $docker compose exec -T erp-mock python -c "import json,urllib.request; data=json.load(urllib.request.urlopen('http://localhost:8080/orders')); print(json.dumps([x['receiptId'] for x in data]))"
if ($LASTEXITCODE -ne 0) { throw 'ERP receipt inspection failed.' }
Assert ($receipts -match [regex]::Escape($order.id)) 'Local ERP receipt matches durable message ID'
Write-Host 'Authenticated smoke suite completed.'
