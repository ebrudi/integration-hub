# API examples

Local base: http://localhost:5180. Start with scripts/Start.cmd. These snippets are interactive PowerShell, not instructions to bypass execution policy. All values are synthetic. Actual verification belongs to [TEST_REPORT](TEST_REPORT.md).

## Authentication and permissions

```powershell
$base = 'http://localhost:5180'
$login = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" -ContentType 'application/json' -Body (@{username='admin';password='IntegrationHub!2026_Local'} | ConvertTo-Json)
$headers = @{Authorization="Bearer $($login.token)"}
Invoke-RestMethod -Uri "$base/api/dashboard" -Headers $headers
```

The password is the public Development default and exists in Git history. JWT expires after one hour; each authenticated request checks current user activity, role and security version. Role/active changes and password resets invalidate old tokens. Demo users are denied outside Development. Client logout clears its token; it is not a general session-revocation endpoint. There is no refresh-token or self-service password-reset flow.

Write = Admin/Integration Developer. Operate = Write plus Operator. Viewer may inspect metadata, but receives no message payload/output. Authorized detail inspection is masked; raw payload reveal requires Write and records PayloadReveal audit.

## Submit and inspect messages

```powershell
$body = @{
 source='SYNTHETIC-BUYER'; target='DEMO-ERP'
 sourceFormat='XML'; targetFormat='JSON'
 payload=(Get-Content -Raw -Encoding UTF8 samples/xml/order.xml)
 idempotencyKey=('synthetic-' + [guid]::NewGuid())
 sendToErp=$true; asyncProcessing=$true
}
$message = Invoke-RestMethod -Method Post -Uri "$base/api/messages" -Headers $headers -ContentType 'application/json; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Depth 32)))
Invoke-RestMethod -Uri "$base/api/messages/$($message.id)" -Headers $headers
Invoke-RestMethod -Uri "$base/api/queues" -Headers $headers
```

Asynchronous submission returns HTTP 202 and a polling location. It persists message/outbox together; inspect final status rather than assuming HTTP acceptance means delivery success. asyncProcessing=false retains synchronous handling. Reusing an idempotency key returns existing work; keys are global to this local workspace.

GET /api/messages accepts search, status, createdFrom, createdTo, page and pageSize (clamped1..100). Dates are UTC-capable ISO timestamps. Lists/dashboard use summaries rather than full payloads. Detail includes authorized masked inspection. GET /api/messages/{id}/payload reveals raw payload/output to Write and audits access.

POST /api/messages/{id}/retry accepts {} or {payload:"corrected text"} for a Failed message with remaining attempts. POST /api/messages/{id}/reprocess accepts the same shape for authorized asynchronous replay of Failed/DeadLettered work, creating a new dispatch generation. Stable message identity suppresses duplicate external effects where the recipient ledger survives. The local ERP ledger is in memory; exactly-once effects across restart are not guaranteed.

GET /api/messages/dead-letters reports current database DeadLettered messages. GET /api/queues reports broker/outbox state. Broker historical DLQ entries can remain after a database message is replayed; these counts describe different things. BasicGet polling does not register a long-lived consumer, so consumer count zero alone is not a failure.

## Mapping preview and immutable save

```powershell
$rules = @(
 @{source='lines';target='items';operation='array';value='[{"source":"sku","target":"code","operation":"uppercase"},{"source":"qty","target":"quantity","operation":"number"}]'}
 @{source='status';target='state';operation='lookup';value='{"values":{"A":"Active"},"default":"Unknown"}'}
)
$preview = @{payload='{"lines":[{"sku":"demo","qty":"2"}],"status":"A"}';sourceFormat='JSON';rules=$rules}
Invoke-RestMethod -Method Post -Uri "$base/api/mappings/preview" -Headers $headers -ContentType 'application/json' -Body ($preview | ConvertTo-Json -Depth 32)
$mapping = Invoke-RestMethod -Method Post -Uri "$base/api/mappings" -Headers $headers -ContentType 'application/json' -Body (@{name='Synthetic repeated lines';rules=$rules} | ConvertTo-Json -Depth 32)
```

Set mappingId to the returned immutable version ID on message submission. GET /api/mappings lists versions. Fourteen operations are copy, constant, uppercase, lowercase, default, concat, number, date, add, multiply, boolean, conditional, array and lookup. Definition save validates configuration without executing sample data. See [mapping rules](product/MAPPING_RULES.md) for strict formats, nesting, lookup schema and work/output budgets.

## Workflow validate, save and run

```powershell
$graph = @{
 name='Synthetic JSON validation'
 nodes=@(
  @{id='start';type='Start'}
  @{id='validate';type='Validate';config=@{requiredPaths='order.id'}}
  @{id='end';type='End'}
 )
 edges=@(@{from='start';to='validate'},@{from='validate';to='end'})
}
Invoke-RestMethod -Method Post -Uri "$base/api/workflows/validate" -Headers $headers -ContentType 'application/json' -Body ($graph | ConvertTo-Json -Depth 32)
$workflow = Invoke-RestMethod -Method Post -Uri "$base/api/workflows" -Headers $headers -ContentType 'application/json' -Body ($graph | ConvertTo-Json -Depth 32)
$execution = Invoke-RestMethod -Method Post -Uri "$base/api/workflows/$($workflow.id)/run" -Headers $headers -ContentType 'application/json' -Body (@{payload='{"order":{"id":"SYN-1"}}';sourceFormat='JSON'} | ConvertTo-Json)
Invoke-RestMethod -Uri "$base/api/workflow-executions/$($execution.id)" -Headers $headers
```

Validate/save require Write; run and execution detail require Operate. GET /api/workflows, /api/workflows/types, /api/workflows/{id} and /api/workflows/{id}/executions provide definitions/types/history. One Start, at least one End, reachable acyclic graph; at most 32 nodes/64 edges and 64000 definition characters. Condition requires true/false labels; Router requires default. Sixteen types: Start, ReceiveMessage, HttpRequest, Webhook, Validate, Transform, Mapping, Filter, Condition, Router, Split, Aggregate, Send, Retry, ErrorHandler, End.

Execution is bounded to 20 seconds,128 steps,100 values per node,2 MB node input/output,8 MB cumulative output and four simultaneous runs per API process. Snapshots are masked and bounded to 4000 characters; masking is inspection protection, not a complete DLP system. Mapping nodes pin an existing mapping UUID. Config permits only known keys/local connection profiles, not arbitrary URLs, credentials or code. Interrupted stale runs are recorded, not automatically replayed as durable distributed workflows.

## EDI inspection

```powershell
$edi = Get-Content -Raw -Encoding UTF8 samples/edi/orders-d96a-release-synthetic.edi
$parsed = Invoke-RestMethod -Method Post -Uri "$base/api/edi/parse" -Headers $headers -ContentType 'application/json' -Body (@{payload=$edi;outputFormat='JSON'} | ConvertTo-Json -Depth 32)
Invoke-RestMethod -Method Post -Uri "$base/api/edi/serialize" -Headers $headers -ContentType 'application/json' -Body (@{document=$parsed.document} | ConvertTo-Json -Depth 64)
```

GET /api/edi/profiles lists two supported synthetic profiles. Parse/serialize require Operate. outputFormat is JSON or XML. Serialization accepts the parsed structural document, not arbitrary business JSON. This module does not add EDI source/target formats to ordinary message transformation. See [precise profiles](edi/PROFILES.md).

## Users, partners and local profiles

Admin-only: GET/POST /api/users; POST /api/users/{id}/update with {role,isActive}; POST /api/users/{id}/password with {password}. Usernames are 3..100 ASCII letters/digits/dot/underscore/hyphen; passwords 16..256 characters. Active Admin self-demotion/deactivation is blocked and administrator membership updates are serialized. No user delete, SSO or self-service recovery is implemented.

GET/POST /api/partners list/create. Write-only POST /api/partners/{id}/update accepts code,name,email,isActive,messageTypes,mappingId,workflowId,connectionProfile. Explicit isActive is required. Associations must exist; messageTypes is a comma-separated supported-format list. A code linked to message history is immutable. GET /api/partners/{id}/details returns selected versions, statistics and latest20 message summaries. Associations are configuration metadata, not automatic workflow invocation on submission.

GET /api/connections lists local-erp-orders and local-erp-health. Write-only POST /api/connections/{id}/test makes a bounded local GET probe and returns success/duration. Profiles are deployment-configured and read-only; there is no general connection CRUD, arbitrary endpoint registry or secret vault.

GET /api/audit requires Admin. Protected unauthenticated requests return 401, disallowed roles 403, invalid definitions 400 and exhausted slots/rate limits 429. HTTP body cap 1,100,000 bytes differs from transformation input 1,000,000 characters and EDI1 MiB UTF-8 cap.
