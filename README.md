# IntegrationHub

A local B2B integration workspace built with .NET 10, Angular 21, PostgreSQL and RabbitMQ. It connects bounded visual workflows, safe mapping, durable messages and synthetic protocol services in one runnable project.

**Release preparation: v0.1.0-beta.** All demo data is synthetic. Apache-2.0 is the selected project license; public publication remains subject to final release checks.

Verified locally: **579 tests/checks**, including 313 backend unit, 23 integration, 19 frontend unit and 23 real Chrome tests. Seven patched services are healthy, and 67 real PNGs are available. Exact accounting and earlier failures are in the [test report](docs/TEST_REPORT.md). The exact seven deployed images match reviewed scans: **zero Critical/High**, with 67 Medium, 28 Low and one Unknown remaining. NuGet, npm and ten exact Python pins report no advisories in checked feeds. Release remains subject to the residual operational gates in [release readiness](docs/RELEASE_READINESS.md) and [security evidence](docs/phase-v/SECURITY.md).

[Türkçe](README.tr.md) · [Actual test results](docs/TEST_REPORT.md) · [API examples](docs/API_EXAMPLES.md) · [Six demos](docs/DEMO_WALKTHROUGH.md) · [Troubleshooting](docs/TROUBLESHOOTING.md)

## What is implemented

| Workspace | Capabilities |
|---|---|
| Workflow designer | Sixteen node types, drag/drop connections, zoom/pan/minimap, undo/redo, immutable versions and real execution; mapping name/version and connection/schema catalogs; session draft preservation and a direct link to the actual monitored outcome |
| Mapping studio | Fourteen bounded operations, nested trees, arrays/lookups, preview, immutable versions and import/export; visible load confirmation, editor focus/scroll and copyable version ID |
| Messaging | Transactional PostgreSQL outbox, RabbitMQ quorum queues, publisher confirms, manual ACK, exponential retry, DLQ and generation-based duplicate protection |
| Connections | Real local HTTP GET/POST/PUT/PATCH/DELETE; SOAP 1.1/1.2 Echo/Fault and self-contained WSDL inspection; FTP/SFTP list/upload/download and filename filters |
| EDI editor | Eight declared synthetic profiles: ORDERS/INVOIC/DESADV/ORDRSP D96A and X12 850/810/856/997 004010; structural validation, visual element editing, JSON/XML, serialization and mapping |
| XML infoset | Ordered namespace URI/prefix/attribute/mixed-content model; supported Unicode, empty elements, XML declarations and UTF-8/UTF-16 byte roundtrip |
| Scheduler and schemas | Interval/five-field cron/timezone, enable/disable/manual trigger/history, bounded overlap protection; versioned JSON subset/XSD/CSV/EDI schema validation and associations |
| Operations and access | Real dashboard/message/queue data, audit search, partner statistics, role-controlled replay and raw reveal, bounded batch replay, Admin dry-run and default-disabled approved content retention, Admin user lifecycle/token revocation |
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

Development users are admin, developer, operator and viewer, with the synthetic local-demo initial password **LocalDemoOnly-ChangeMe-2026!**. The values in `.env.example` and the Compose fallbacks are public examples for local development only; never use them in production or expose the development sandbox publicly. Optional `.env` overrides must be supplied before first seeding; changing `DEMO_PASSWORD` later does not rotate existing hashes. Use Admin password reset. Production rejects demo identities and the public signing-key prefix; no default production administrator is created.

The protocol mock initializes random local credentials automatically. Credentials use AES-256-GCM envelopes with a separate runtime master-key volume; SFTP requires its provisioned host fingerprint. No generated key/password is checked in. Preserve all protocol data/secret/key/trust volumes. The asynchronous key-provider boundary has a bounded local file implementation; no cloud KMS or rotation service is activated.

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

Local performance smoke on the isolated patched stack: API p95 **13.89ms** for20 requests; eight real broker jobs completed in **2.193s** at concurrency4. These small observations are not production capacity/SLO evidence; see [environment and results](docs/phase-v/PERFORMANCE.md).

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
- Retention previews never erase content. A separately enabled Admin operation erases at most50 approved records' content while retaining identity/idempotency/audit. File polling through schedules is not an archival watcher/deduplication ledger.
- Payload masking is bounded inspection, not general PII/DLP. ERP mock idempotency receipts are process-local; no durable distributed exactly-once claim.
- Static UI labels are bilingual; some server diagnostics/identifiers remain English. Unsaved workflow drafts survive workspace navigation in memory, but reload/sign-out discards them. Workflow-origin monitor records cannot use legacy message replay. RabbitMQ remains on the tested 4.2 patch line, whose community support has ended; the patched PostgreSQL helper is amd64-specific. Production HA/rotation/load and hosted CI remain unverified.

[Security review](docs/phase-iii/SECURITY_REVIEW.md) · [Architecture](docs/ARCHITECTURE.md) · [Roadmap](docs/ROADMAP.md) · [Release preparation](docs/RELEASE_PREPARATION.md)

## Actual application captures

![Mapping studio](screenshots/phase5-loaded-mapping.png)
![Workflow designer](screenshots/phase5-workflow-mapping.png)
![EDI inspector](screenshots/phase4-edi-inspector.png)

Images are genuine local synthetic application captures. The [Phase V UI evidence](docs/phase-v/UI.md) records the 23-case regression and exact viewport/theme/language scope. Actual owner-journey captures stay ignored; historical screenshot business metadata requires owner review before publication.

## License and publication

IntegrationHub is licensed under the [Apache License 2.0](LICENSE). Review the [dependency obligations](docs/product/DEPENDENCY_LICENSES.md) and [third-party notices](THIRD_PARTY_NOTICES.md). Dependency licenses remain separate from the project license; public publication follows the release checklist.

## Release and recovery audit

[Encrypted backup/isolated restore](docs/phase-iv/BACKUP_RESTORE.md), [local TLS/DR examples](docs/phase-iv/PRODUCTION_OPERATIONS.md), [clean-install evidence](docs/phase-iv/CLEAN_INSTALL.md) and [manual retention](docs/phase-iv/RETENTION.md) describe tested boundaries. Retention execution defaults off; tests never erase the preserved workspace. These examples do not establish production RPO/RTO, full KMS or public TLS readiness.

Additional local checks: Backup-Restore-Check.cmd, Clean-Install-Check.cmd, `node scripts/tls-check.mjs`, `node scripts/nginx-dns-check.mjs`, `node scripts/production-config-check.mjs` and `node scripts/docs-check.mjs`. Run them sequentially; complete frontend installation/build before browser tests. Fresh-volume installation reuses an existing frontend image and does not establish an independent clean-machine install.

MIT and Apache-2.0 are compared in the [license review](docs/phase-iv/LICENSE_REVIEW.md); Apache-2.0 is recommended, with the final choice left to the owner. [Publication checklist](docs/GITHUB_PUBLISH_CHECKLIST.md) includes scanner, Git author privacy, hosted CI and owner approval gates. No public repository or push is authorized.
