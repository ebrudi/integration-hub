# IntegrationHub

A local B2B integration workspace built with .NET 10, Angular 21, PostgreSQL and RabbitMQ. It connects bounded visual workflows, safe mapping, durable messages and synthetic protocol services in one runnable project.

**Release preparation: v0.1.0-beta — unpublished.** All demo data is synthetic. No public repository, push, paid service or final project-license decision has been made.

Local evidence: **473 passing tests/checks**, seven healthy services and 28 real PNGs. Container OS scanning is blocked by advisory database download failure; production/public release gates remain open. See [test report](docs/TEST_REPORT.md) and [scan status](docs/phase-iii/IMAGE_SCAN.md).

[Türkçe](README.tr.md) · [Actual test results](docs/TEST_REPORT.md) · [API examples](docs/API_EXAMPLES.md) · [Six demos](docs/DEMO_WALKTHROUGH.md) · [Troubleshooting](docs/TROUBLESHOOTING.md)

## What is implemented

| Workspace | Capabilities |
|---|---|
| Workflow designer | Sixteen node types, drag/drop and editable connections, zoom/pan/minimap, undo/redo, validation, immutable versions, real execution and masked node history |
| Mapping studio | Fourteen bounded operations, nested field trees, arrays and lookups, preview/test data, versioning and strict JSON import/export |
| Messaging | Transactional PostgreSQL outbox, RabbitMQ quorum queues, publisher confirms, manual ACK, exponential retry, DLQ and generation-based duplicate protection |
| Connections | Real local HTTP GET/POST/PUT/PATCH/DELETE; SOAP 1.1/1.2 Echo/Fault and self-contained WSDL inspection; FTP/SFTP list/upload/download and filename filters |
| EDI editor | Eight declared synthetic profiles: ORDERS/INVOIC/DESADV/ORDRSP D96A and X12 850/810/856/997 004010; structural validation, visual element editing, JSON/XML, serialization and mapping |
| XML infoset | Ordered namespace URI/prefix/attribute/mixed-content model; supported Unicode, empty elements, XML declarations and UTF-8/UTF-16 byte roundtrip |
| Scheduler and schemas | Interval/five-field cron/timezone, enable/disable/manual trigger/history, bounded overlap protection; versioned JSON subset/XSD/CSV/EDI schema validation and associations |
| Operations and access | Real dashboard/message/queue data, audit search, partner statistics, role-controlled replay and raw reveal, bounded batch replay, preview-only retention, Admin user lifecycle/token revocation |
| UI | English/Turkish labels, persistent light/dark preferences, responsive workspaces and actual application screenshots |

Scope and limits are explicit in [EDI/XML](docs/phase-iii/EDI_XML.md), [protocols](docs/phase-iii/PROTOCOLS.md), [mapping rules](docs/product/MAPPING_RULES.md) and [known issues](docs/KNOWN_ISSUES.md). Exact final build/test/performance/browser outcomes belong to [TEST_REPORT](docs/TEST_REPORT.md); source implementation alone is not a passing acceptance result.

## Start locally

Requires Docker Desktop with Linux containers and Compose. Host backend development uses .NET SDK 10.0.402. Angular builds use pinned Docker Node 22.22.0, so the existing host Node installation stays unchanged.

```powershell
cd C:\Projects\integration-hub
.\scripts\Start.cmd
.\scripts\Status.cmd
```

The equivalent Compose startup is:

```powershell
docker compose up --build -d
```

| Endpoint | Address |
|---|---|
| Console | http://localhost:4280 |
| API health | http://localhost:5180/health |
| Development OpenAPI | http://localhost:5180/openapi/v1.json |

Windows launchers resolve Docker for their process when it is absent from PATH. Existing PowerShell policy is preserved. The Compose configuration includes API, worker, web, PostgreSQL, RabbitMQ, ERP mock and a protocol mock; only API/web publish loopback ports.

Development users are admin, developer, operator and viewer, with public synthetic initial password **IntegrationHub!2026_Local**. These public defaults already exist in Git history. Optional .env overrides must be supplied before first seeding; changing DEMO_PASSWORD later does not rotate existing hashes. Use Admin password reset. Production rejects demo identities and the public signing-key prefix; no default production administrator is created.

The protocol mock initializes random local credentials automatically. Credentials use AES-256-GCM envelopes with a separate runtime master-key volume; SFTP requires its provisioned host fingerprint. No generated key/password is checked in. Preserve all protocol data/secret/key/trust volumes. This local envelope store is not an enterprise KMS/HSM or generic credential vault.

```powershell
.\scripts\Stop.cmd
```

Stop preserves volumes. The production override is a **configuration starting point**, not a complete deployment: private secrets/non-demo users, TLS, backups and operational review remain required. Do not deploy the Development sandbox publicly.

## Demos and verification

[Demo A–F](docs/DEMO_WALKTHROUGH.md) cover XML order delivery, EDI mapping to ERP, SFTP CSV transformation, retry/DLQ recovery, a real scheduled workflow and SOAP response mapping.

```powershell
.\scripts\Test.cmd
.\scripts\E2E.cmd
node scripts/phase3-smoke.mjs
node scripts/production-security-check.mjs
```

Run login-heavy suites sequentially. Tests respect the server's rate-limit windows. Automated container tests create isolated local resources; ordinary startup/testing does not reset project data. CI is defined in .github/workflows; no hosted result is claimed until it actually runs.

## Architecture

```mermaid
flowchart LR
  Browser[Angular] --> Web[Nonroot Nginx]
  Web --> API[API / workflow / scheduler / schemas]
  API --> DB[(PostgreSQL and outbox)]
  Worker[Background worker] --> DB
  Worker --> Broker[RabbitMQ quorum queues]
  Broker --> Worker
  API --> Mock[Local HTTP / SOAP / FTP / SFTP mock]
  API --> ERP[Synthetic ERP]
  Worker --> ERP
```

The modular monolith has separate API/worker processes and additive migration histories for messages, workflows and operations. Workflow execution is bounded to 20 seconds, 128 token steps and four concurrent API runs. Scheduler uses a 90-second fenced lease and coalesces missed periods; it is not distributed long-running orchestration. Broker retry delays are 10/20 seconds with three processing attempts. Historical broker DLQ depth differs from current database dead letters.

## Security and limits

- Fixed local profiles only: no arbitrary URL/host registry, credential CRUD, WS-Security, FTPS or binary transfer. FTP is explicitly unencrypted. SFTP host verification is mandatory.
- XML infoset roundtrip is separate from the legacy business mapping projection. XML lexical spelling, arbitrary encodings and DTDs are not losslessly preserved; the original local-name mapping model remains intentionally different.
- Eight EDI grammars are declared synthetic subsets, not complete standard/partner certification.
- Cron is numeric five-field syntax with a bounded 366-day search; intervals are 60–86400 seconds. Schema validation is a documented subset, not full JSON Schema/XSD coverage.
- Retention is saved policy plus eligibility preview; it deletes no records. File polling through schedules is not an archival watcher/deduplication ledger.
- Payload masking is bounded inspection, not general PII/DLP. ERP mock idempotency receipts are process-local; no durable distributed exactly-once claim.
- Static UI labels are bilingual; some server diagnostics and identifiers remain English. Production load/availability, OS image CVEs, account recovery/secret rotation and hosted CI remain separate release gates.

[Security review](docs/phase-iii/SECURITY_REVIEW.md) · [Architecture](docs/ARCHITECTURE.md) · [Roadmap](docs/ROADMAP.md) · [Release preparation](docs/RELEASE_PREPARATION.md)

## Actual application captures

![Mapping studio](screenshots/mapping-studio.png)
![Workflow designer](screenshots/workflow-designer.png)
![EDI inspector](screenshots/edi-inspector.png)

Images are genuine local synthetic application captures. The [Phase III UI report](docs/phase-iii/UI_VERIFICATION.md) records the inspected screenshots and exact browser acceptance scope.

## License and publication

The suggested source license is Apache-2.0; the owner has not selected a final license and no source license grant is implied. Review the [proposal](docs/product/LICENSE_PROPOSAL.md), [dependency obligations](docs/product/DEPENDENCY_LICENSES.md) and [third-party notices](THIRD_PARTY_NOTICES.md). Creating ebrudi/integration-hub, pushing, selecting visibility and publishing v0.1.0-beta require owner approval.
