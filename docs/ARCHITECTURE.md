# Architecture

```mermaid
flowchart LR
  UI[Angular] --> Proxy[Same-origin Nginx]
  Proxy --> API[ASP.NET Core API]
  API --> App[Bounded application engines]
  App --> Domain[Domain]
  API --> DB[(PostgreSQL)]
  API --> WF[Workflow runtime]
  WF --> ERP[Local ERP mock]
  DB --> Outbox[Worker outbox publisher]
  Outbox --> MQ[RabbitMQ quorum queues]
  MQ --> Worker[Manual ACK worker]
  Worker --> DB
  Worker --> ERP
  Worker --> Retry[10s / 20s retry queues]
  Retry --> MQ
  Worker --> DLQ[Durable dead-letter queue]
```

Modular monolith plus separate worker preserve Clean Architecture dependencies. WorkflowDbContext uses additive tables and separate migration history in the same PostgreSQL database. HubDbContext owns messages/outbox/users/partners/mappings/audit. Frozen migration snapshots preserve upgrades; no database reset is required.

## Delivery semantics

Synchronous submission remains available. Async submission commits message/outbox atomically before 202. Persistent mandatory publishing waits for confirms; a crash before marking the outbox may redeliver. Generation/attempt/state checks prevent duplicate application work. ACK follows committed processing; retries and DLQ use transactional outbox entries. Infrastructure failures reconnect with backoff without consuming application attempts. Three application attempts use 10s/20s delays before DLQ. Corrected reprocessing creates a new generation; historical broker DLQ envelopes remain.

Transport is at least once with application deduplication. ERP receipts are process-local; distributed exactly-once behavior is not claimed.

## Workflow boundary

Immutable definitions allow 32 nodes/64 edges, one Start, reachable End, whitelisted configuration and no cycles. Limits include 20 seconds, 128 token steps, 100 split items, four concurrent API runs, three node retries and bounded payload/output sizes. HTTP destinations are two server-controlled local profiles; redirects/user URLs are prohibited. History stores masked snapshots. Recovery only interrupts runs older than the bounded live-execution window.

## Authorization and runtime

JWT checks signature/issuer/audience/lifetime and current database active status/role/security version. Password/role/status changes revoke subsequent requests. Viewer cannot read payloads; operators receive masked content; developers/admins may request audited raw reveal. Metadata SQL projections omit payload columns. Production rejects public signing defaults and development demo accounts; no production administrator is seeded.

.NET SDK 10.0.402 and dependency locks remain. Angular 21 uses Docker Node 22.22.0 because host Node 20.18.0 is unsupported. Loopback ports 4280/5180 only; PostgreSQL/RabbitMQ/ERP stay internal. API/worker/web run nonroot with read-only roots, dropped capabilities and no-new-privileges. Redis is unnecessary. See ADRs and phase-ii/FEATURE_MATRIX.md.