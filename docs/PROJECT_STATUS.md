# Project status

Updated 2026-11-26. **Verified working local MVP plus extended visual mapping rules.** UI http://localhost:4280; API http://localhost:5180. Six Compose services are running healthy. Project license/publication decisions remain pending; no remote or public release is configured.

## Implemented and verified

The backend uses .NET 10 and Clean Architecture, with a PostgreSQL migration and model snapshot, JWT authentication and four server-enforced roles. It provides bounded XML/JSON/CSV transformations, durable messages and history, search, filtering, pagination, a data-driven dashboard, audit records, idempotency, corrected retries, backoff, attempt limits and Pending recovery. A separate worker shares the safe processor; the synthetic ERP enables an actual XML→JSON delivery scenario.

Angular 21 provides a navy/teal responsive console, light/dark themes, partial EN/TR text, real message monitoring, partner creation/listing and visual mapping with pointer drag, source discovery/type inference, preview and immutable versions. Twelve safe operations cover copy/constant/casing/concat/default/number/date/add/multiply/boolean/conditional. Configuration validation is independent of sample payloads; no user code runs.

## Evidence

- Builds: .NET, 0 warnings and 0 errors; strict Angular AOT/linker/esbuild production build passed.
- Tests: 63 backend unit tests, 3 real PostgreSQL integration tests, 5 frontend unit tests, 5 Chrome E2E tests, 31 API smoke checks and 6 ERP runtime tests passed.
- Data: 26 messages and 10 mapping versions survived PostgreSQL/API/worker restart.
- Package audits: 0 known findings for current restored graphs; direct/transitive license declarations inventoried.
- Actual dashboard/mapping screenshots inspected; bilingual README, scripts and API/rule documentation supplied.

See TEST_REPORT for exact commands, timing, chronological failures and scope. GitHub Actions is defined but has not run remotely.

## Phase accounting

Phase 0 is complete. The Phase 1 foundation and Phase 2 core MVP are verified. The Phase 3 designer, rules, preview, validation and versioning MVP is verified, including advanced rules; a full schema registry, tree editing and array iteration remain. Phase 4 has durable polling retry/recovery and basic partners; RabbitMQ is provisioned only, with no dispatch/outbox/DLQ/workflow. Phase 5 EDI/SOAP/FTP/SFTP/webhooks/full localization/users remain roadmap work. Phase 6 local MVP quality/docs/screenshots/release draft are prepared; production and remote release gates remain open.

## Safe continuation

Use the main branch and AGENTS/NEXT_STEPS. Docker PATH is resolved only inside project launchers. Host Node, global settings, Codex and other projects were not changed. Existing PowerShell execution policy remains intact; use Windows .cmd or portable Node commands. All data is synthetic. Stop.cmd preserves volumes. No publication, license grant, external service activation or paid API was performed.
