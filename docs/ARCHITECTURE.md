# Architecture

```mermaid
flowchart LR
  UI[Angular workspace] --> Proxy[Same-origin Nginx]
  Proxy --> API[ASP.NET Core modular API]
  API --> App[Bounded application engines]
  App --> Domain[Domain records]
  API --> DB[(PostgreSQL)]
  Scheduler[API scheduler pump] --> Workflow[WorkflowEngine]
  API --> Workflow
  Workflow --> Schemas[Immutable schema registry]
  Workflow --> Adapters[HTTP SOAP FTP SFTP adapters]
  Adapters --> Mock[Internal protocol mock]
  Mock --> Cipher[Encrypted secrets / separate key / pinned trust volumes]
  DB --> Outbox[Worker outbox publisher]
  Outbox --> MQ[RabbitMQ quorum queues]
  MQ --> Worker[Manual ACK worker]
  Worker --> DB
  Worker --> ERP[Internal synthetic ERP]
  Worker --> Retry[10s / 20s retry queues]
  Retry --> MQ
  Worker --> DLQ[Historical durable DLQ]
```

## Boundaries and storage

Modular monolith plus separate message worker; no new product microservice is required. The protocol mock is a synthetic test/development fixture serving multiple transports. HubDbContext owns messages/outbox/users/partners/mappings/audit; WorkflowDbContext owns definitions/executions; OperationsDbContext owns schema versions/schedules/runs/retention settings. Each additive context has its own migration history in the same PostgreSQL database. Frozen snapshots and real upgrade/coexistence tests preserve existing data.

## Delivery and orchestration

Async submissions atomically persist a message and outbox before202. Persistent mandatory broker publications wait for confirms; ACK follows committed processing. Generation/attempt/state checks suppress duplicate application work. Three application attempts use10/20-second delays before DLQ; infrastructure failures reconnect without consuming business attempts. Corrected reprocess starts a fresh generation. Historical broker DLQ counts differ from current actionable DB failures. Transport is at least once; ERP receipts are process-local, not distributed exactly-once.

Sixteen workflow types remain compatible. HttpRequest can invoke six fixed protocol profiles; Transform parses declared EDIFACT/X12 profiles into structural JSON; Validate can resolve an immutable schemaId. Existing Mapping/Send behavior remains. Execution bounds include32 nodes/64 edges, 20 seconds, 128 steps, 100 split items, four concurrent runs and three bounded retries. Unknown destinations, code and cycles are rejected. Histories contain masked snapshots.

The five-second scheduler pump shares the actual WorkflowEngine, execution store, audit and admission cap. Intervals are60..86400seconds; cron is a bounded numeric five-field subset with explicit timezone. Row locks/SKIP LOCKED, a 90-second lease, a 30-second remaining-budget check and fenced completion protect overlap/recovery. Missed periods coalesce. See ADR007 for failure semantics; long-running distributed orchestration is deferred.

## Protocol and data security

Six configured local profiles cover five HTTP verbs, self-contained SOAP 1.1/1.2 Echo/Fault, FTP and pinned SFTP password/private-key operations. Arbitrary hosts/paths, redirects, custom Authorization and uncontrolled XML resolution are prohibited. Text transfers and listings are bounded. FTP remains unencrypted and local-only. AES-256-GCM encrypts credentials with filename-associated data; master key, ciphertext, trust and files use separate project volumes. API mounts keys/secrets/trust read-only. This is local key separation, not production KMS.

Legacy XML mapping projection remains compatible. A separately selected ordered XML infoset preserves namespace URI/prefix, attributes, repeated/empty elements, mixed content, declaration and supported UTF encodings. Parser normalization prevents lexical byte-for-byte equivalence. DTD/network access is prohibited. EDI remains eight original synthetic structural grammars without standards certification. JSON Schema/XSD/CSV validation is explicitly bounded; retention settings coexist with separately opted-in, Admin-approved bounded logical content erasure; identities/idempotency/audit remain. See ADR0010.

JWT validation includes current database account status/role/security version. Admin password/role/status changes revoke subsequent requests. Viewer payload access is denied; default inspection masks structured and embedded payloads; Write-only raw reveal is audited. Metadata projections omit raw bodies. Production rejects demo identities and public signing defaults; no production administrator is seeded.

## Runtime

SDK 10.0.402 and exact package locks; Angular21 builds with Docker Node 22.22.0, leaving host 20.18.0 untouched. Only127.0.0.1 ports4280/5180 are published. Seven project services use health checks, persistent data where needed, restart policies and CPU/memory caps. API/worker/web/ERP/protocol mock are nonroot, read-only, cap-dropALL/no-new-privileges; standard database/broker images retain their required startup permissions. Production override requires private values but is not a certified deployment. Local TLS and encrypted backup/isolated restore rehearsals are documented in phase-iv. Production key rotation/KMS, full DR and representative capacity remain gates; current seven-image assessment is in SECURITY_AUDIT.

Phase IV key retrieval uses ICredentialKeyProvider with cancellation and zeroed disposable key material. The local file provider preserves the existing v1 envelopes and read-only key-volume boundary; no cloud implementation exists. Retention approvals use process-local HMAC and transactional policy/eligibility/replay checks, with a maximum50-record batch and execution disabled by default.

## Phase V workflow observation and image supply chain

Each new real workflow execution is atomically paired with one masked workflow-origin monitored message. Actual node/terminal outcomes update that identity; legacy outbox/dispatcher/processor/replay reject it, preventing duplicate Send. Interrupted recovery fences late completion without replaying side effects. Historical runs are not backfilled. See [ADR0011](adr/0011-workflow-monitoring-identity.md).

Final pinned images have verified official advisory DB/layer evidence and exact live platform/config matches. PostgreSQL helper uses pinned Go and a signed same-branch Alpine patch; unused Python installers stay out of runtime stages. Main broker hostname is stable for persisted node identity. Remaining findings, amd64/support limits and owner publication gates remain in SECURITY_AUDIT.
