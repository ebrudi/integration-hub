# IntegrationHub

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Angular 21](https://img.shields.io/badge/Angular-21-DD0031) ![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-4169E1) ![Docker Compose](https://img.shields.io/badge/Docker-Compose-2496ED)

A B2B integration workspace for transforming messages, designing field mappings and tracing delivery to a local ERP sandbox. Built as a modular .NET monolith with an Angular operations console and a separate retry worker.

[Türkçe](README.tr.md) · [Architecture](docs/ARCHITECTURE.md) · [Actual test results](docs/TEST_REPORT.md) · [API examples](docs/API_EXAMPLES.md) · [Project status](docs/PROJECT_STATUS.md)

## Current scope

- JWT login and backend role policies for Admin, Integration Developer, Operator and Viewer.
- Dashboard counts, success rate, duration and seven-day activity derived from stored messages.
- XML, JSON and CSV transformations; durable payload, output, correlation ID and processing history.
- Message search, status filtering, pagination, inspection and authorized retry.
- Visual field mapping with drag-and-drop, preview and saved versions. Bounded rules: copy, constant, uppercase/lowercase, concatenation, default, decimal/boolean conversion, checked addition/multiplication, date formatting and conditional string selection.
- PostgreSQL persistence and EF Core migrations; separate database-polling retry worker.
- Local ERP mock with idempotency keys; partner listing and creation form/API; admin audit feed.
- Responsive navy/teal interface, light/dark mode and partial English/Turkish interface text.

The working MVP has been verified locally through Docker Compose, backend/frontend builds, automated tests and real-browser workflows. See the [test report](docs/TEST_REPORT.md) for exact commands, counts, checkpoints and remaining limits. Deferred capabilities below remain outside the verified MVP.

## Run locally

Requirements: Docker Desktop with Linux containers and Docker Compose. Git is needed to clone; .NET SDK 10 is required only for host builds/tests. The frontend image uses Node 22.22.0, avoiding changes to your global Node installation.

```powershell
cd C:\Projects\integration-hub
docker compose up --build -d
```

On Windows, use the `.cmd` launchers below. They resolve Docker at its standard installation path when it is absent from PATH, without changing global settings:

```powershell
.\scripts\Start.cmd
.\scripts\Status.cmd
```

| Service | Local address |
|---|---|
| Angular console | http://localhost:4280 |
| API health | http://localhost:5180/health |
| Development OpenAPI JSON | http://localhost:5180/openapi/v1.json |

PowerShell execution policy blocked `.ps1` files in the development environment. The `.cmd` launchers do not change or bypass that policy. The optional `.ps1` scripts remain available where existing policy permits.

Only web/API ports are published, bound to `127.0.0.1`. PostgreSQL, RabbitMQ and ERP mock remain on the Compose network. Existing services on ports 4280 or 5180 must be resolved before startup; no other project should be stopped automatically.

Development accounts: `admin`, `developer`, `operator`, `viewer`. Default password for all four: `IntegrationHub!2026_Local`. These public synthetic demo credentials are seeded only in Development. The Compose file intentionally starts a local Development sandbox. Do not expose this configuration publicly.

Optionally copy `.env.example` to `.env` before first startup to override local demo settings. `.env` is ignored by Git. Seeded user hashes live in the PostgreSQL volume: changing `DEMO_PASSWORD` later does not update existing users. No production identity provisioning is implemented.

```powershell
.\scripts\Stop.cmd
```

Stopping preserves named database/broker volumes. Do not remove volumes if their local data is needed.

## Try the demo

1. Sign in as `admin` and open **Message monitor**.
2. Submit the sample XML payload with JSON output and **Deliver to local ERP mock** enabled. Inspect the resulting status, output and timeline.
3. Submit `samples/csv/customers.csv` as CSV -> JSON with ERP delivery disabled.
4. Submit `samples/json/products.json` as JSON -> XML with ERP delivery disabled.
5. Open **Mapping studio**, connect source fields to target paths, preview the example input and save a mapping version. Select the saved mapping in Message monitor, or pass its ID to the API, to apply that exact version.
6. Submit malformed XML to create a failed message. Retry is available to operational roles; corrected payload replay is supported by the API. Replaying unchanged malformed input fails again. The total attempt budget is three.

[Mapping rule reference](docs/product/MAPPING_RULES.md) documents all 12 operations, exact date formats, conditional configuration and limits. [Sample documentation](samples/README.md) describes namespace, Unicode, quoted CSV, null and array cases. EDIFACT/X12 files are future parser fixtures; the current engine rejects EDI formats.

## Application screenshots

Actual running application with synthetic local data; dashboard and mapping screenshots were captured during browser verification and visually inspected.

![IntegrationHub dashboard with persisted synthetic message activity](screenshots/dashboard.png)

![IntegrationHub mapping studio with source fields, safe rules and transformation preview](screenshots/mapping-studio.png)

## Architecture

```mermaid
flowchart LR
  Browser[Angular console] --> Web[Nginx]
  Web --> API[ASP.NET Core API]
  API --> App[Application rules and transformation]
  App --> DB[(PostgreSQL)]
  Worker[Retry worker] --> DB
  API --> ERP[Local ERP mock]
  Worker --> ERP
  Broker[RabbitMQ - provisioned for next phase]
```

```mermaid
flowchart LR
  Receive[Receive and persist] --> Transform[Parse and transform]
  Transform -->|valid| Deliver[Optional local ERP delivery]
  Transform -->|invalid| Failed[Failed and history]
  Deliver -->|success| Successful[Successful]
  Deliver -->|transport failure| Retry[Bounded retry with backoff]
  Retry --> Transform
```

`src/IntegrationHub.Domain`, `Application`, `Infrastructure`, `API` and `Worker` separate business models, safe transformation logic, persistence and hosts. This diagram describes current message handling; a configurable visual workflow engine is deferred. See [architecture](docs/ARCHITECTURE.md) and ADRs for decisions.

## Build and verify

```powershell
dotnet build IntegrationHub.slnx --configuration Release
dotnet test IntegrationHub.slnx --configuration Release
node scripts/smoke.mjs
.\scripts\Test.cmd
.\scripts\E2E.cmd
node scripts/performance.mjs
```

The portable smoke runner works with host Node 20.18.0; Angular compilation still uses Docker Node 22.22.0. Smoke checks require the running Compose environment. `Test.cmd` runs backend tests, frontend build/tests in a compatible Node container, then API smoke checks and local ERP HTTP tests. Browser E2E instructions and actual outcomes are recorded in [TEST_REPORT](docs/TEST_REPORT.md). `E2E.cmd` uses an installed Chrome or Edge browser plus the project Playwright package against the running stack. The performance script measures 20 sequential dashboard reads; it is a local smoke baseline, not a capacity benchmark. No hosted CI result is asserted here.

## Limits and next steps

- RabbitMQ is provisioned but is not yet the message transport. The worker polls PostgreSQL; a durable outbox, broker acknowledgement and DLQ are deferred.
- Visual workflow editing, connection management, SOAP/FTP/SFTP, EDI parsing, user administration and full localization are deferred.
- XML is normalized by local names; namespace prefixes/URIs are not preserved. Mixed content and empty arrays are not a lossless round-trip representation. XML/CSV values remain text unless a mapping converts them; CSV output requires flat object arrays.
- ERP receipts and deduplication are in memory and reset with its container. Exactly-once delivery across restarts is not guaranteed.
- Dashboard aggregation and message list payloads need scaling/retention work. Retry and dependency security follow-ups are tracked in the [security review](docs/security/REVIEW.md) and [known issues](docs/KNOWN_ISSUES.md).
- No real customer data, external enterprise system or paid API is needed. No GitHub publication has been performed by this setup.

[Roadmap](docs/ROADMAP.md) · [Acceptance criteria](docs/product/ACCEPTANCE.md) · [Security policy](SECURITY.md) · [Contribution guide](CONTRIBUTING.md)

## License

Final project license is pending owner approval. Apache-2.0 is proposed in [license options](docs/product/LICENSE_PROPOSAL.md); no open-source license grant is implied by this proposal. Dependency licenses remain applicable independently. [Third-party notices](THIRD_PARTY_NOTICES.md) preserve the installed browser dependency license texts.
