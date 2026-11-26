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

GET /api/edi/profiles lists eight supported synthetic profiles; GET /api/edi/examples returns their {profile,payload} examples. Parse/serialize require Operate. outputFormat is JSON or XML. Serialization accepts the structural document, not arbitrary business JSON. POST /api/edi/map accepts {payload,rules,targetFormat} and applies bounded mapping to parsed structural JSON; for the canonical ORDERS sample, segments.2.elements.1.0 is its BGM document ID. Workflow input supports EDIFACT/X12: use Transform to parse to JSON before Mapping. Ordinary message submission still supports XML/JSON/CSV only. See [precise profiles](edi/PROFILES.md).

## Users, partners and local profiles

Admin-only: GET/POST /api/users; POST /api/users/{id}/update with {role,isActive}; POST /api/users/{id}/password with {password}. Usernames are 3..100 ASCII letters/digits/dot/underscore/hyphen; passwords 16..256 characters. Active Admin self-demotion/deactivation is blocked and administrator membership updates are serialized. No user delete, SSO or self-service recovery is implemented.

GET/POST /api/partners list/create. Write-only POST /api/partners/{id}/update accepts code,name,email,isActive,messageTypes,mappingId,workflowId,connectionProfile. Explicit isActive is required. Associations must exist; messageTypes is a comma-separated supported-format list. A code linked to message history is immutable. GET /api/partners/{id}/details returns selected versions, statistics and latest20 message summaries. Associations are configuration metadata, not automatic workflow invocation on submission.

GET /api/connections lists local-erp-orders and local-erp-health. Write-only POST /api/connections/{id}/test makes a bounded local GET probe and returns success/duration. Profiles are deployment-configured and read-only; there is no general connection CRUD, arbitrary endpoint registry or secret vault.

GET /api/audit requires Admin and accepts search (up to100 characters), from/to ISO timestamps and limit (1..200). Protected unauthenticated requests return401, disallowed roles403, invalid definitions400 and exhausted slots/rate limits429. HTTP body cap1,100,000 bytes differs from transformation input1,000,000 characters and EDI1MiB UTF-8 cap.


## Phase III protocol adapters

The six configured profiles are local-http, local-soap11, local-soap12, local-ftp, local-sftp and local-sftp-key. They supplement the two legacy ERP profiles; they are not arbitrary Internet destinations. Credentials are generated in the isolated mock, encrypted with AES-256-GCM and injected server-side. Request DTOs cannot supply credentials, hostnames or arbitrary URLs.

```powershell
Invoke-RestMethod -Uri "$base/api/connectors" -Headers $headers
$http = @{
 operation='POST'; body='{"synthetic":true}'
 headers=@{'X-Correlation-ID'='SYN-HTTP-1';'Idempotency-Key'='SYN-HTTP-1'}
 query=@{source='demo'}; timeoutSeconds=5; maxAttempts=2
}
Invoke-RestMethod -Method Post -Uri "$base/api/connectors/local-http/execute" -Headers $headers -ContentType 'application/json' -Body ($http | ConvertTo-Json -Depth 12)
Invoke-RestMethod -Uri "$base/api/connectors/local-soap12/wsdl" -Headers $headers
Invoke-RestMethod -Method Post -Uri "$base/api/connectors/local-soap12/execute" -Headers $headers -ContentType 'application/json' -Body (@{operation='Echo';body='Synthetic SOAP message'} | ConvertTo-Json)
Invoke-RestMethod -Method Post -Uri "$base/api/connectors/local-sftp-key/execute" -Headers $headers -ContentType 'application/json' -Body (@{operation='download';fileName='customers.csv'} | ConvertTo-Json)
```

Execute/WSDL require Operate; metadata/history require authenticated access. Connector HTTP 200 means the operation result is available: inspect statusCode and fault for actual remote success. SOAP Fault may carry statusCode500 inside that result; workflow treats faults/failed statuses as node failures.

HTTP operations are GET/POST/PUT/PATCH/DELETE, fixed path /echo. Body applies to POST/PUT/PATCH. At most eight query fields and eight headers; allowed headers: Accept, Content-Type, X-Correlation-ID, X-Demo-Mode, Idempotency-Key. Authorization/Host/Cookie injection is rejected. Per-attempt timeout 1..10 seconds; attempts 1..3; POST retries require an explicit idempotency key. Four shared connector slots also cover WSDL inspection. Responses/transfers are capped at 1 MB; file lists at 100.

SOAP operations are Echo/Fault only; body is escaped message text. Inspection accepts a self-contained WSDL 1.1 document, not imported WSDLs, arbitrary service code generation, WS-Security or attachments. File operations are list/upload/download; use pattern for a bounded filename glob and fileName for a simple ASCII leaf filename. Upload body is UTF-8 text, not a base64/binary transfer. FTP is plaintext and isolated; SFTP host pinning cannot be disabled.

GET /api/connectors/history returns safe latest 100 operation audit entries. [Protocol documentation](phase-iii/PROTOCOLS.md) records exact authentication, limits, encryption and actual isolated transport tests.

To use an adapter in a workflow, select an HttpRequest node with string configuration:

```json
{"id":"file","type":"HttpRequest","config":{"connection":"local-sftp-key","operation":"download","fileName":"customers.csv"}}
```

Follow it with Transform targetFormat=JSON. HTTP headers/query inside workflow config are JSON strings, for example headers='{"X-Correlation-ID":"SYN-1"}'. Payload flows into the request body. Connector timeout/retry DTO fields are available through the direct API; workflow config accepts only its declared keys. Existing Send/Webhook ERP behavior remains unchanged.

## XML ordered infoset roundtrip

```powershell
$xml = '<?xml version="1.0" encoding="UTF-8"?><o:Order xmlns:o="urn:synthetic"><o:Line/>before<o:Line>item</o:Line>after</o:Order>'
$info = Invoke-RestMethod -Method Post -Uri "$base/api/xml/parse" -Headers $headers -ContentType 'application/json' -Body (@{payload=$xml} | ConvertTo-Json)
$roundtrip = Invoke-RestMethod -Method Post -Uri "$base/api/xml/serialize" -Headers $headers -ContentType 'application/json' -Body (@{document=$info.document} | ConvertTo-Json -Depth 100)
$roundtrip.xml
```

Operate is required. Parse returns document/xml/byteLength/encoding/limitations; serialize returns xml/base64/encoding. POST /api/xml/parse-bytes accepts {base64} to preserve actual UTF-8/UTF-16 endian/BOM metadata. The infoset preserves ordered elements/attributes/text/CDATA/comments/PIs with namespace URI and prefix; it is separate from the business mapping XML projection. DTD/entities/network resolution and unsupported encodings are rejected. JSON/base64 overhead counts toward the unchanged HTTP byte cap; not every1MiB XML can be submitted again as its expanded JSON model. See [fidelity boundaries](phase-iii/EDI_XML.md).

## Schema registry

GET /api/schemas lists latest 100 immutable versions; GET /api/schemas/{id} returns one. Write-only POST /api/schemas accepts name,kind,definition and optional existing mappingId/workflowId associations. Saving the same name creates the next immutable version. Import/export UI uses these contracts; no separate undocumented import endpoint is needed.

Operate-only POST /api/schemas/validate accepts {kind,definition,payload} and returns {valid,errors}; HTTP 200 alone does not mean valid.

```powershell
$definition = '{"type":"object","required":["id"],"properties":{"id":{"type":"string"}},"additionalProperties":false}'
Invoke-RestMethod -Method Post -Uri "$base/api/schemas" -Headers $headers -ContentType 'application/json' -Body (@{name='Synthetic schema';kind='JSON';definition=$definition} | ConvertTo-Json)
Invoke-RestMethod -Method Post -Uri "$base/api/schemas/validate" -Headers $headers -ContentType 'application/json' -Body (@{kind='JSON';definition=$definition;payload='{"id":"SYN-1"}'} | ConvertTo-Json)
```

Kinds: JSON, XSD, CSV, EDI. JSON supports a bounded declared subset: type/properties/required/items/enum/additionalProperties/minLength/maxLength/minimum/maximum; no remote references or full draft claim. XSD disables DTDs, external include/import/redefine, regex/assertions and unbounded/large occurrence values. CSV definition is {"columns":[{"name":"id","type":"string","required":true}]}, with 1..100 unique columns and string/number/boolean types. EDI definition is one exact supported profile identifier. Definition limit 64,000 characters; validation payload limits and error/work caps apply.

## Scheduler

The following assumes $workflow is an existing immutable workflow version, such as the earlier example.

```powershell
$schedule = Invoke-RestMethod -Method Post -Uri "$base/api/schedules" -Headers $headers -ContentType 'application/json' -Body (@{
 name='Synthetic scheduled workflow'; workflowId=$workflow.id
 kind='Interval'; expression='60'; timezone='UTC'; isEnabled=$false
 payload='{"order":{"id":"SYN-1"}}'; sourceFormat='JSON'
} | ConvertTo-Json)
Invoke-RestMethod -Method Post -Uri "$base/api/schedules/$($schedule.id)/trigger" -Headers $headers -ContentType 'application/json' -Body '{}'
Invoke-RestMethod -Uri "$base/api/schedules/$($schedule.id)/runs" -Headers $headers
Invoke-RestMethod -Method Post -Uri "$base/api/schedules/$($schedule.id)/toggle" -Headers $headers -ContentType 'application/json' -Body '{"isEnabled":true}'
```

Create/toggle require Write; manual trigger requires Operate. GET /api/schedules omits payloads; runs returns latest 50 history records. Disable the example with the toggle body {"isEnabled":false} when finished. At most20 total schedules. Disabled schedules can still be manually triggered.

Interval is 60..86400 seconds. Cron is five numeric fields (minute hour day month weekday), with lists/ranges/steps and a 366-day search bound; unsupported syntax or no occurrence in that bound is rejected. Timezone is explicit, next-run timestamps are UTC instants, polling is every 5 seconds. Missed intervals coalesce; the 90-second fenced lease and actual bounded workflow execution prevent overlap within the declared local runtime. This is not general distributed durable scheduling.

## Batch replay and retention

Operate-only POST /api/operations/reprocess accepts {"ids":["message-guid"]}, maximum 20 distinct IDs. Returns batchId and per-item Queued/Skipped/Missing. Only eligible asynchronous Failed/DeadLettered messages are replayed. Batch and individual changes are audited; generations/state checks preserve duplicate protection. A batch is a bounded sequence of per-message transactions, not an atomic all-or-nothing business transaction.

Admin-only GET/POST /api/operations/retention reads/saves {"retentionDays":90}, range 7..3650. Response mode is PreviewOnly with current eligible counts on GET. No message/workflow/audit data is deleted. Do not infer automatic cleanup from a saved retention value.

## Phase IV retention

Admin-only endpoints: GET /api/operations/retention/capabilities; POST /api/operations/retention/preview with {"batchLimit":20}; POST /api/operations/retention/execute with {"approvalToken":"<fresh actor-bound token>","confirmation":"ERASE APPROVED CONTENT"}. Execution returns409 while the default gate is disabled. Preview never erases content. Do not execute against preserved data for a demo. See [bounded scope](phase-iv/RETENTION.md).

## Workflow canvas coordinates

API-authored workflow nodes should supply meaningful x/y positions. Omitted positions are zero; the visual editor preserves those coordinates and has no automatic layout. Use spaced bounded positions or arrange nodes in the editor, then save a new immutable version. This affects the canvas, not execution semantics. Message history is returned in ascending timestamp then record-ID order, including recovered DLQ attempts.
