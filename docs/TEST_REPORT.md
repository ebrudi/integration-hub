# Test report

Date: 2026-11-26. Result: **local MVP and extended twelve-operation mapping increment verified**. Full enterprise roadmap completion and production certification are not claimed.

## Latest actual results

| Check | Result | Evidence |
|---|---|---|
| .NET Release compile | 0 errors / 0 warnings | API, Worker and solution build logs; pinned SDK 10.0.402 host |
| Backend unit | 63 passed, 0 failed/skipped | Final Windows Test.cmd; 479 ms test duration |
| PostgreSQL integration | 3 passed, 0 failed/skipped | Real Testcontainers PostgreSQL 17.9; 12 sec in root final script |
| Frontend unit | 5 passed, 0 failed/skipped | Final Node 22 Docker run; 388 ms |
| Angular production build | Passed, 487723 JS bytes | Strict ngc, official linker and esbuild inside Docker |
| Chrome E2E | 5 passed, 0 failed/skipped | Root E2E.cmd; 15.8 sec; real running Compose app |
| Authenticated API smoke | 31 checks passed | node scripts/smoke.mjs through Windows Test.cmd |
| ERP runtime | 6 passed | Actual unprivileged ERP container; 0.041 sec after stdout-only reporting fix |
| Full stack startup | Passed | Start.cmd runs Compose build/up/wait; all six services healthy |
| Restart persistence | Passed | 26 messages and 10 immutable mapping versions retained after PostgreSQL/API/worker restart |
| Package vulnerability scan | 0 known findings reported | Restored NuGet graph; npm audited 78 packages / 77 installed |
| License declarations | Inventoried | 85 NuGet and 103 npm lock entries; exact provenance/caveats in product inventories |
| Documentation links | 49 local links valid at checkpoint | Source notices made portable; code snippets excluded from link parsing |
| Visual review | Passed | Actual dashboard/mapping PNGs opened; no overflow/clipped controls; source types fixed and browser-asserted |

## Commands executed

```text
scripts\Start.cmd
scripts\Test.cmd
scripts\E2E.cmd
node scripts/smoke.mjs
node scripts/persistence.mjs
node scripts/performance.mjs
dotnet build IntegrationHub.slnx --configuration Release
dotnet test IntegrationHub.slnx --configuration Release --no-restore --logger trx
dotnet restore <project> --locked-mode
dotnet list IntegrationHub.slnx package --vulnerable --include-transitive --format json --no-restore
docker compose build api worker
docker compose up --build -d --wait
docker run --rm <project-readonly-mount> -w /app node:22.22.0-alpine npm test
docker compose exec -T erp-mock python -
```

Test.cmd actually completed 63 backend unit and 3 integration tests, Angular build, 3 frontend unit tests at that checkpoint, 31 API checks and 6 ERP tests with exit code 0. The later source-type correction added two meaningful frontend tests; final targeted Docker unit run passed 5/5 and the complete five-scenario Chrome regression passed again. No backend/package changes followed that targeted correction. A final legal-text-only rebuild preserves the identical application JS bundle.

## Tested behavior

- JWT login, incorrect password, unauthenticated 401 responses and Viewer 403 responses; role-controlled UI and API.
- XML/JSON/CSV transformation, UTF-8 BOM, namespaces/projection, xsi:nil, arrays, decimals, escaping, quoted CSV/newlines, limits and XXE rejection.
- XML→JSON delivery to local ERP with matching durable message-ID receipt; duplicate-key API replay and ERP duplicate suppression.
- Stored history, filtering/pagination, corrected retry, maximum attempts/backoff and concurrent processing through two DbContext instances with one attempt.
- Mapping pointer drag, preview, immutable versions, saved mapping execution; required/default/constant/type rules.
- Complete-date deterministic formatting, checked arithmetic, strict invariant numeric syntax, boolean conversion, bounded conditional JSON and multi-source concatenation.
- Data-independent definition save, invalid rule/configuration/null rejection; no arbitrary code.
- Real database dashboard/audit, mobile/theme checks and accurate source-schema JSON type labels.

## Performance scope

20 sequential authenticated dashboard reads against 7 synthetic messages: mean 9.25 ms, p95 13.20 ms, max 15.19 ms. This is a tiny local smoke baseline, not capacity, concurrency or production performance certification.

## Failures resolved during development

Initial Ryuk TLS failures, NuGet DNS failures and npm tarball timeouts were retried safely. CLI install rolled back on ETIMEDOUT; the official Angular AOT compiler/linker plus a smaller build chain replaced it. OpenApi 2.0.0 and test SSH dependency advisories were fixed before clean final package scans. Runtime smoke exposed BOM parsing and decimal-overflow handling defects; regression coverage now protects them. A source-type badge heuristic was replaced with real JSON inference. Existing PowerShell policy prevented .ps1 execution; it was not changed or bypassed, and .cmd/Node entrypoints were verified. Stale HTTP keep-alive after service restart was handled in the bounded read-only persistence probe.

Detailed chronology: [historical checkpoints](test-history/2026-11-26.md). Raw logs/TRX/Playwright JSON remain in ignored local artifacts and can be regenerated. Passing unit test progress originally written to stderr was rerouted to stdout to avoid misleading PowerShell 5 NativeCommandError wrapping; exit codes were preserved.

## Not executed / remaining scope

Remote GitHub Actions, container OS CVE scanning, production load/availability testing and full enterprise security certification were not executed. Broker/outbox/DLQ, workflow and EDI/advanced connectors are not implemented merely because infrastructure or fixtures exist. See KNOWN_ISSUES and ROADMAP. No push/public release or project-license selection occurred.
