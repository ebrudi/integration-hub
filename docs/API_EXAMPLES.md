# API examples

These PowerShell examples match the current minimal API contract. Start Compose first using `docker compose up --build -d` or `.\scripts\Start.cmd` on Windows. The direct local API base is `http://localhost:5180`; the web console proxies `/api` to the same service. Actual verification results are in [TEST_REPORT](TEST_REPORT.md).

Windows execution policy blocked the `.ps1` scripts in the audited environment. Use `.cmd` launchers without changing policy. The PowerShell snippets below can be entered interactively; optional `.ps1` files are for environments whose existing policy permits them. Run API smoke checks with `node scripts/smoke.mjs` (host Node 20.18.0 is sufficient). Frontend builds still use Docker Node 22.22.0.

## Login

```powershell
$base = 'http://localhost:5180'
$login = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" `
  -ContentType 'application/json' `
  -Body (@{username='admin'; password='IntegrationHub!2026_Local'} | ConvertTo-Json)
$headers = @{Authorization="Bearer $($login.token)"}
Invoke-RestMethod -Uri "$base/api/dashboard" -Headers $headers
```

The password above is the public local Development default. Use your configured value if overridden at initial seeding. Tokens expire after one hour. No refresh-token or user provisioning API is available.

## XML order -> JSON -> local ERP

```powershell
$body = @{
  source='Synthetic commerce'
  target='Local ERP'
  sourceFormat='XML'
  targetFormat='JSON'
  payload=(Get-Content -Raw -Encoding UTF8 samples/xml/order.xml)
  idempotencyKey=('demo-order-' + [guid]::NewGuid())
  sendToErp=$true
}
$message = Invoke-RestMethod -Method Post -Uri "$base/api/messages" `
  -Headers $headers -ContentType 'application/json; charset=utf-8' `
  -Body ([Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Depth 32)))
$message | Select-Object id,correlationId,status,attempts,output,error
Invoke-RestMethod -Uri "$base/api/messages/$($message.id)" -Headers $headers
```

A successfully accepted HTTP request can contain `status='Failed'` when transformation or delivery failed; inspect the message status and error. Repeating the same idempotency key returns the stored message rather than creating new work. Keys are global to this single demo workspace; do not reuse them for different business payloads.

CSV -> JSON: change `sourceFormat` to `CSV`, load `samples/csv/customers.csv`, keep JSON target and use `sendToErp=$false`. JSON -> XML: load `samples/json/products.json`, use source JSON, target XML and disable ERP delivery. ERP demo delivery accepts JSON output only.

## Search and inspect

```powershell
Invoke-RestMethod -Uri "$base/api/messages?status=Failed&page=1&pageSize=10" -Headers $headers
Invoke-RestMethod -Uri "$base/api/messages?search=Synthetic&page=1&pageSize=10" -Headers $headers
```

Response: `{items,total,page,pageSize}`. Page size is clamped to1..100. Search covers source, target and correlation ID. Detail includes history; message list currently also exposes payload/output to authenticated roles.

## Preview and save mapping

```powershell
$rules = @(
  @{source='order.id'; target='orderNumber'; operation='copy'; required=$true}
  @{source='order.customer'; target='customerName'; operation='uppercase'; required=$true}
  @{source='order.total'; target='amount'; operation='number'; required=$true}
  @{source=''; target='origin'; operation='constant'; value='IntegrationHub'; required=$false}
)
$preview = @{
  payload='{"order":{"id":"DEMO-1001","customer":"Example Trading","total":"249.90"}}'
  sourceFormat='JSON'
  rules=$rules
}
Invoke-RestMethod -Method Post -Uri "$base/api/mappings/preview" `
  -Headers $headers -ContentType 'application/json' `
  -Body ($preview | ConvertTo-Json -Depth 32)
$mapping = Invoke-RestMethod -Method Post -Uri "$base/api/mappings" `
  -Headers $headers -ContentType 'application/json' `
  -Body (@{name='Commerce to ERP'; rules=$rules} | ConvertTo-Json -Depth 32)
Invoke-RestMethod -Uri "$base/api/mappings" -Headers $headers
```

Preview returns `{output}` where output is serialized JSON text. Saved mapping response contains `id`, `name`, `version` and `rules`. Saving the same name creates a new version. Set `mappingId=$mapping.id` on a subsequent message submission to apply that exact saved version.

Supported operations are `copy`, `constant`, `uppercase`, `lowercase`, `default`, `concat`, `number`, `date`, `add`, `multiply`, `boolean`, `conditional`. Source/target paths use dot notation; source array indexes may be numeric path components. For concatenation, source is a comma-separated list of paths and value is the separator. No user code, JavaScript or arbitrary expressions are executed. [Mapping rule reference](product/MAPPING_RULES.md) documents all accepted values and limits.

Advanced rules use the same request shape:

```json
[
  {"source":"order.date","target":"businessDate","operation":"date","value":"yyyyMMdd"},
  {"source":"order.total","target":"withFee","operation":"add","value":"10.25"},
  {"source":"order.total","target":"doubleAmount","operation":"multiply","value":"2"},
  {"source":"order.active","target":"active","operation":"boolean"},
  {"source":"order.status","target":"route","operation":"conditional","value":"{\"equals\":\"approved\",\"then\":\"READY\",\"else\":\"HOLD\"}"}
]
```

For example, input `{"order":{"date":"2026-11-26T10:15:00+03:00","total":"25.50","active":"true","status":"approved"}}` produces businessDate `20261126`, withFee35.75, doubleAmount51, active true and route `READY`. Outputs are a date string, decimal JSON numbers, a typed boolean and a conditional string respectively.

Date output permits only `yyyy-MM-dd`, `yyyyMMdd`, `O`, `dd.MM.yyyy`. Input must match complete whitelisted calendar formats; omitted timezone is UTC and explicit offsets are retained. Numeric conversions accept invariant dot decimals/sign/whitespace, not grouping commas or exponent notation. Arithmetic overflow fails validation. Boolean accepts exact lowercase true/false. Conditional configuration must have exactly three string keys equals/then/else; ordinal equality is case-sensitive, duplicate/extra keys fail and no code runs. Saving validates configuration without sample data; preview validates source values. Duplicate target paths and parent/child collisions are rejected.

## Retry and repair

```powershell
# $failedId must identify an existing Failed message with remaining attempt budget.
Invoke-RestMethod -Method Post -Uri "$base/api/messages/$failedId/retry" `
  -Headers $headers -ContentType 'application/json' -Body '{}'

# To repair a malformed payload before a retry:
$repair = @{payload='<order><id>DEMO-REPAIRED</id></order>'}
Invoke-RestMethod -Method Post -Uri "$base/api/messages/$failedId/retry" `
  -Headers $headers -ContentType 'application/json' -Body ($repair | ConvertTo-Json)
```

Only failed messages may be retried; total processing attempts are bounded at three. Repair replaces current payload; this MVP does not retain the original payload snapshot in audit history. Use a new message for a distinct business event. HTTP transport failures are scheduled with exponential backoff; parse errors need correction. RabbitMQ dead-letter delivery is not implemented.

## Endpoint and role reference

| Method / path | Permission |
|---|---|
| GET /health | Anonymous, database connectivity |
| POST /api/auth/login | Anonymous, login rate limit |
| GET /api/dashboard | Any authenticated role |
| GET /api/system/health | Any authenticated role; reports configured component scope, not broker liveness |
| GET /api/messages | Any authenticated role |
| GET /api/messages/{id} | Any authenticated role |
| POST /api/messages | Admin, Integration Developer, Operator |
| POST /api/messages/{id}/retry | Admin, Integration Developer, Operator |
| GET /api/mappings | Any authenticated role |
| POST /api/mappings | Admin, Integration Developer |
| POST /api/mappings/preview | Admin, Integration Developer |
| GET /api/partners | Any authenticated role |
| POST /api/partners | Admin, Integration Developer |
| GET /api/audit | Admin |

Partner creation accepts `code`, `name`, `email`, `isActive`, `messageTypes`; edit/deactivate endpoints are not implemented. Unauthenticated protected requests return401; role violations return403. Request body cap is1,100,000 bytes; transformation input cap is1,000,000 characters. Limits are distinct for UTF-8 multibyte text. Do not send secrets or real customer payloads.
