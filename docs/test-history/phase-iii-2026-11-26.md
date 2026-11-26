# Test report

Date: 2026-11-26. Result: **473 tests/checks passed for the local beta scope**. The container OS scan is blocked, not passed. Production readiness, full standards conformance, hosted CI and publication are not claimed.

## Final observed suites

| Suite/check | Actual result | Local evidence |
|---|---|---|
| Phase II baseline rerun |311 passed; clean 10 commits, 15 PNGs, 6 healthy services before edits|phase3-baseline-test/e2e/production logs|
| Release solution build |0 warnings/0 errors; 13.38s|artifacts/phase3-quality-build.log|
| Backend unit |304 passed, 0 failed/skipped; 1s|artifacts/phase3-quality-tests/*.trx, phase3-quality-dotnet.log|
| Real integration |9 passed, 0 failed/skipped; 2m55s|Same final TRX; PostgreSQL 17.9/RabbitMQ 4.2.5 plus actual protocol mock|
| Frontend unit |15 passed; 971.658ms|phase-iii/UI_VERIFICATION.md; phase3-ui-final-unit.log|
| Strict Angular build |Passed; 644523 JS bytes; Docker Node 22.22.0|UI verification and actual build output|
| Chrome E2E |18 passed; 0 failed/skipped/flaky; 381.202s|tests/e2e/results.json; phase3-ui-final-e2e.log|
| Original API smoke |31 passed|artifacts/phase3-quality-legacy-api.log|
| Phase II API smoke |35 passed|artifacts/phase3-quality-phase2-api.log|
| Phase III API smoke |46 passed|artifacts/phase3-quality-api.log|
| Isolated production identity |9 passed|artifacts/phase3-final-production-security.log|
| ERP runtime |6 passed; 0.292s|artifacts/phase3-quality-erp.log|
| Restart persistence |Passed; 106 messages/47 mapping versions plus workflow/users/partners/schemas/schedules/runs/retention and encrypted pinned SFTP access|artifacts/phase3-quality-persistence.log|
| Docker |7 healthy, CPU/RAM limits; only 4280/5180 loopback published|Compose rebuild/up/wait and final inspect|
| Performance |Engine/API/queue/SQL smoke passed; actual measurements, not capacity thresholds|phase-iii/PERFORMANCE.md and ignored JSON artifacts|
| Package audits |NuGet 7 solution projects, npm and 10 pinned Python packages:0 reported advisory findings|phase3-nuget/npm audits; protocol Python advisory JSON|
| License declarations |8 restored assets including benchmark:87 unique NuGet entries/14 direct; 103 npm lock entries; 10 Python pins/full supplied notices|product inventories and phase-iii/PROTOCOL_LICENSES.md|
| OS image scan |**Blocked/unverified**: advisory DB download unexpected EOF; no CVE result|phase-iii/IMAGE_SCAN.md|
| Static source/docs |227 UTF-8 text files inspected; 121 local Markdown links resolved; git diff checks passed|Root final source/link inspection|
| Bounded secret/history scan |0 known private-prefix matches; public synthetic defaults explicitly remain|artifacts/phase3-final-secret-scan.json; independent SECURITY_REVIEW|

The 473 total is 304+9+15+18+31+35+46+9+6. Focused protocol 15 unit/1 integration and EDI/XML runs are already included in backend totals, not added again. Performance, health, screenshots and persistence are reported separately. Earlier development reruns are not counted. The historical Phase II report is retained in test-history/phase-ii-2026-11-26.md.

Raw artifacts/traces/secrets remain ignored. UI report is a factual summary of actual tool output and final JSON, not an invented raw transcript. E2E verified source matches UI commit76bba40; final backend-only retry/profile validation fixes were independently reviewed and covered by the final304/9backend and46HTTP suites, without weakening UI contracts.

## Executed commands

```text
scripts\Test.cmd                # baseline revalidation before existing edits
scripts\E2E.cmd                 # baseline13 and final18 real Chrome cases
dotnet build IntegrationHub.slnx --configuration Release --no-restore
dotnet test IntegrationHub.slnx --configuration Release --no-restore --logger trx
docker compose up --build -d --wait
npm run build && npm test        # pinned project Docker Node 22.22.0
node scripts/smoke.mjs
node scripts/phase2-smoke.mjs
node scripts/phase3-smoke.mjs
node scripts/production-security-check.mjs
node scripts/persistence.mjs
dotnet run --project tests/IntegrationHub.Benchmarks --configuration Release
node scripts/phase3-performance.mjs
docker compose exec -T erp-mock python -  # tests/erp-mock/test_http.py on stdin
dotnet list IntegrationHub.slnx package --vulnerable --include-transitive --format json --no-restore
npm audit --audit-level=high --json
docker compose -f docker-compose.yml -f docker-compose.production.yml config --quiet
git diff --check
```

Production configuration was validated with temporary process-only random variables, not deployed over the retained development database. Existing PowerShell execution policy was preserved; project.cmd launchers/process-only PATH were used. CI definition now includes PhaseIII, performance and restart checks; no hosted workflow has executed.

## Acceptance covered

Actual HTTP/SOAP 1.1/1.2/WSDL/Fault, FTP and pinned SFTP password/private-key transfers, filters, timeout/status retry, wrong-pin and wrong-AES-key rejection run against a real isolated mock. Separate database tests verify frozen models, additive migrations, uniqueness/relations, row locks/SKIP LOCKED and retained data. Existing broker tests cover confirms, outage/outbox recovery, duplicates, actual10/20sTTL retry/DLQ, replay and broker restart.

The46-check live suite covers all 6 profiles, 8 EDI roundtrips, XML namespaces/mixed/Unicode, schema versions and actual workflow validation, three real protocol workflow retry attempts, incompatible-operation rejection, EDI-to-ERP/SFTP-to-CSV-to-JSON/SOAP-to-mapping demos, role denial, positive bounded batch enqueue/corrected recovery, preview-only retention and a real 60-second automatic scheduled run.

Chrome18 includes original13 flows plus protocols/Viewer controls, 8 EDI editor/mapping, XML, schema/import/export/scheduler and a60 desktop+15 mobile matrix. The matrix checks actual API/page errors and widths; it paced navigation and waited real login/API windows. Server limits remained enabled.

## Failures found and corrected

- XML declaration writer behavior and stricter-than-original ORDERS/850 helpers were corrected; original optional business fields remain accepted.
- RSA client-key interoperability failed; ECDSA P256 authenticated with the same strict host pin.
- Independent audit found lease timing/fencing, XSD resource facets, SFTP canonicalization, WSDL admission, embedded sensitive strings and plaintext credentials. Source fixes and regression evidence are documented in SECURITY_REVIEW.
- Protocol workflow retry token/timeout handling and static idempotency-key collision were fixed. Invalid profile operations/missing filenames now fail before execution.
- Browser failures exposed actual477px scheduler overflow at390px, duplicate/stale fetches causing429, ambiguous selectors/labels, missing focus markup and Viewer control bindings. Real UI/selector fixes preserved assertions and policies; final18 passed.
- Grype database initialization failed unexpected EOF after a safe cache retry. It remains blocked; no TLS/database validation was disabled and an empty result is not a passing scan.
- Automatic approval rejected cleanup of a generated partial public scanner DB. It remains ignored; no deletion bypass or app-volume removal occurred.

## Remaining gates

OS image review, observed remote CI, clean-machine human installation, sustained production capacity/HA/TLS/KMS/backups/retention enforcement, broader connector/schema/cron/EDI scope and final owner license/publication approval remain open. See KNOWN_ISSUES, NEXT_STEPS and phase-iii reports.
