# IntegrationHub

A local B2B integration workspace with .NET 10, Angular 21, PostgreSQL, RabbitMQ and a separate worker. Synthetic data only. No paid service, public push or release has been activated. The project license remains pending owner approval.

[Türkçe](README.tr.md) · [Actual tests](docs/TEST_REPORT.md) · [API examples](docs/API_EXAMPLES.md) · [Demo](docs/DEMO_WALKTHROUGH.md) · [Troubleshooting](docs/TROUBLESHOOTING.md)

## Implemented scope

- Four JWT roles with server policies; Admin user creation, role/active changes and password reset. Account/security-version checks invalidate old tokens after relevant changes. Development identities cannot authenticate outside Development.
- XML/JSON/CSV transformation and fourteen bounded mapping operations, including relative per-item arrays and exact-key lookups; preview and immutable versions.
- Sixteen workflow node types, a bounded DAG executor, immutable definitions and stored execution history with masked inspection snapshots.
- Durable asynchronous dispatch: transactional PostgreSQL outbox, RabbitMQ publisher confirms, manual ACK after durable processing, quorum queues, bounded retry and DLQ visibility. Synchronous submission remains available.
- Two synthetic EDI order profiles: ORDERS D96A and X12 850 004010. Structural JSON/XML projections and model round-trip serialization; no full-standard conformance claim.
- Partner create/edit/inactivate, validated mapping/workflow associations, code-linked message history/statistics. Two configured local HTTP profiles expose read-only metadata and tests.
- Dashboard, message filtering, authorized replay/payload access, audit feed, responsive layout and partial English/Turkish localization.

The [feature matrix](docs/phase-ii/FEATURE_MATRIX.md) separates implementation from remaining work. Latest acceptance evidence belongs to [TEST_REPORT](docs/TEST_REPORT.md). Source/target tree editing and mapping import/export UI are undergoing final browser verification; source presence alone is not a passed browser check.

## Run locally

Docker Desktop with Linux containers and Compose is required. Host builds/tests use .NET SDK 10. Angular uses pinned Docker Node 22.22.0; no global Node update is needed.

```powershell
cd C:\Projects\integration-hub
.\scripts\Start.cmd
.\scripts\Status.cmd
```

| Service | Address |
|---|---|
| Console | http://localhost:4280 |
| API health | http://localhost:5180/health |
| Development OpenAPI | http://localhost:5180/openapi/v1.json |

Windows launchers resolve Docker process-locally when absent from PATH. Existing PowerShell policy is preserved. API/web bind to loopback; database, broker and ERP mock stay inside Compose.

Development users: admin, developer, operator, viewer. Public synthetic initial password: `IntegrationHub!2026_Local`. These defaults exist in source/history; they are not private deployment credentials. Compose intentionally starts a Development sandbox. Copy .env.example to .env before first startup to override defaults. Changing DEMO_PASSWORD later does not update stored hashes; use Admin password reset. Outside Development, the public signing-key prefix is rejected and Development demo identities are denied. This is not a production deployment recipe.

```powershell
.\scripts\Stop.cmd
```

Stop preserves persistent volumes. Do not remove database/broker data to resolve ordinary errors.

## Demo and verification

Follow the [walkthrough](docs/DEMO_WALKTHROUGH.md). See the [fourteen-operation mapping reference](docs/product/MAPPING_RULES.md) and [EDI profiles](docs/edi/PROFILES.md) for exact contracts.

```powershell
.\scripts\Test.cmd
.\scripts\E2E.cmd
node scripts/smoke.mjs
```

Actual commands, counts and pending checks are in TEST_REPORT. Angular builds use Docker Node 22; portable smoke/Playwright entry points support existing host Node. No remote CI/public release result is claimed.

## Architecture and limits

```mermaid
flowchart LR
  Browser[Angular] --> Web[Nginx]
  Web --> API[API and workflow module]
  API --> DB[(PostgreSQL and outbox)]
  Worker[Worker and outbox publisher] --> DB
  Worker --> Broker[RabbitMQ quorum queues]
  Broker --> Worker
  API --> ERP[Local synthetic ERP]
  Worker --> ERP
```

Workflow execution is an in-process DAG, bounded to 20 seconds, 128 steps and four concurrent API runs. It is not a distributed long-running orchestration service. Broker retries use 10/20-second delay queues and a total three-attempt budget. Current database DLQ state differs from historical broker dead letters; replay does not erase broker history. BasicGet polling can show zero broker consumers while the worker is functioning.

The ERP mock receipt ledger is process memory. External exactly-once side effects across restarts are not guaranteed. XML uses a local-name projection; namespace URI/prefix fidelity, mixed content and arbitrary empty-array round trips remain limited. SOAP, FTP/SFTP, six additional EDI families, an editable general connector/secret registry, full localization, SSO and production operations remain deferred.

[Known issues](docs/KNOWN_ISSUES.md) · [Security review](docs/security/PHASE_II_REVIEW.md) · [Architecture](docs/ARCHITECTURE.md) · [Release preparation](docs/RELEASE_PREPARATION.md)

## Screenshots and license

Actual synthetic application captures; exact checkpoint evidence belongs to TEST_REPORT.

![Dashboard](screenshots/dashboard.png)
![Mapping studio](screenshots/mapping-studio.png)

![Workflow designer](screenshots/workflow-designer.png)
![EDI inspector](screenshots/edi-inspector.png)

Verified local regression: 199 backend unit, 7 real container integration, 11 frontend unit and 13 Chrome E2E tests passed. API/security/runtime checks are recorded separately in [TEST_REPORT](docs/TEST_REPORT.md).

Final project license is pending owner approval; no source license grant is implied. [Third-party notices](THIRD_PARTY_NOTICES.md) preserve dependency obligations. No push/publication or final license selection is authorized by these instructions.
