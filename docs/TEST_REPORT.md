# Test report

Date: 2026-11-26. Result: local Phase II increment verified on the preserved MVP. Full enterprise scope, standards certification and production readiness are not claimed.

## Final observed results

| Check | Actual result | Evidence |
|---|---|---|
| Baseline revalidation | 113 tests/checks passed; six healthy services; seven existing commits | artifacts/phase2-baseline logs; original totals below |
| .NET Release solution build | 0 warnings, 0 errors; 14.28 seconds | artifacts/phase2-final-build.log |
| Backend unit | 199 passed, 0 failed/skipped; 1 second test duration | artifacts/phase2-final-tests/*.trx, phase2-final-dotnet.log |
| Real container integration | 7 passed, 0 failed/skipped; 1m10s | Same final TRX; PostgreSQL 17.9 and RabbitMQ 4.2.5 |
| Frontend unit | 11 passed; 327ms | phase-ii/UI_VERIFICATION.md, actual agent execution output |
| Strict Angular production build | Passed; 573277 JS bytes | Same UI verification; Docker Node 22.22.0 |
| Chrome E2E | 13 passed; 1.5 minutes; no skipped tests | Same UI verification; hardened running Compose stack |
| Original API smoke | 31 checks passed | artifacts/phase2-final-legacy-api.log |
| Phase II API smoke | 35 checks passed | artifacts/phase2-final-api.log |
| Isolated production identity checks | 9 passed | artifacts/phase2-production-security.log |
| ERP runtime contract | 6 passed; 0.061 seconds | artifacts/phase2-final-erp.log |
| Restart persistence | Passed: 69 messages, 29 mapping versions, workflow/user/partner IDs and workflow history retained | artifacts/phase2-final-persistence.log |
| Hardened Compose deployment | All six healthy after rebuild and restart | artifacts/phase2-hardened-deploy.log |
| Container controls | API/worker user app UID1654; web nginx UID101; all read-only, cap-drop ALL, no-new-privileges | docker inspect / exec; runtime health and browser/API suites |
| Dependency audits | Seven restored NuGet projects: 0 reported findings; final npm audit: 0 at all severities | phase2-whole-nuget-audit.json; phase2-final-npm-audit.json |
| License inventory | 87 NuGet package/version entries, 14 distinct direct packages; existing 103 npm lock entries retained | product inventories and THIRD_PARTY_NOTICES.md; notices present in API/worker images |
| Source/Markdown inspection | Final 158 UTF-8 text files without replacement/mojibake markers; 79 local links resolved | Root Python scan, inline/fenced code excluded |
| Bounded private-prefix scan | 187 current nonignored nonimage files: 0 matches; original seven commits separately inspected | No exhaustive secret-absence claim; public synthetic defaults explicitly remain in history |
| Visual review | 15 actual PNGs reviewed by UI agent; root also opened workflow, EDI, mapping collections and users | screenshots/; UI_VERIFICATION.md |

Artifact logs are local ignored evidence, not checked-in generated credentials or traces. UI_VERIFICATION is a written summary of actual tool results, not an invented raw transcript. Counts above are separate test suites/checks; overlapping development reruns are not added to final totals. The historical MVP report is preserved in test-history/mvp-final-2026-11-26.md.

## Commands executed

```text
scripts\Test.cmd                  # baseline before Phase II edits
scripts\E2E.cmd                   # baseline and final browser suite
dotnet test IntegrationHub.slnx --configuration Release --no-restore --logger trx
dotnet build IntegrationHub.slnx --configuration Release --no-restore
docker compose up --build -d --wait --wait-timeout 180
npm run build && npm test          # project Docker Node 22.22.0
node scripts/smoke.mjs
node scripts/phase2-smoke.mjs
node scripts/production-security-check.mjs
docker compose exec -T erp-mock python -  # tests/erp-mock/test_http.py stdin
node scripts/persistence.mjs
npm audit --audit-level=high --json # project Docker Node, read-only mount
git diff --check
```

Existing Windows PowerShell execution policy was not changed or bypassed. Project .cmd launchers and process-only Docker PATH were used. Test.cmd/CI now include Phase II smoke; isolated production checks are separately runnable and defined in CI. Hosted GitHub Actions has not run.

## What the tests actually cover

Unit tests cover workflow graph/configuration validation, branching/token flow, bounded split/aggregate/retry/error routes, masking including escaped JSON keys and malformed input, EDI delimiters/envelopes/roundtrip and array/lookup resource limits. Integration tests use real temporary databases/brokers: additive migrations and frozen snapshots, account revocation/production helpers, independent workflow migration history, constraints, confirms, duplicate delivery, real broker outage/outbox recovery, actual 10/20s TTL retries, three-attempt DLQ, corrected replay and broker persistence.

The 35-check HTTP suite exercises XML mapping through a six-node workflow to the ERP, immutable versions/history, Viewer denial, cycle/URL rejection, both EDI profiles, two actual local connection tests, partner mapping inheritance and activation, masking/audited raw access, admin lifecycle/JWT revocation, actual failing ERP delivery to DLQ and operator corrected reprocessing. The original 31 checks continue to pass.

Browser coverage includes the original five flows, administration/partner/connection flows, array+lookup preview/save/export/import/invalid-import retention, actual visual workflow construction/run/history/mobile layout, both EDI profiles, async monitoring/CSV/date filters, language/theme persistence, masked reveal and Viewer restrictions. Authentication pacing respects the unchanged ten-per-minute server policy.

## Failures found and corrected

- Escaped JSON sensitive keys bypassed an initial shortcut; parser-first masking and fail-closed malformed structured payloads fixed it, with regressions.
- Workflow per-token routing/retry idempotency and live-run recovery grace were corrected and tested.
- Initial full build hit a concurrent test-host DLL lock; the final frozen-source build passed with zero warnings/errors.
- Browser async rendering, mobile overflow, strict selectors and a malformed EDI sample were corrected without disabling tests.
- A sequential root smoke run reached 429 after browser logins. The harness now waits one real rate-limit window and permits one bounded login retry; final 35 checks passed. Server policy was not relaxed.
- The isolated production harness initially exited with unsettled Node top-level await; lifetime/cleanup was fixed and nine checks passed.
- Documentation inspection initially mistook inline PowerShell code for a Markdown link; parsing excluded code and 56 actual local links passed.
- A Windows default-encoding rewrite was detected during final review and corrected to explicit UTF-8; the final text scan passed.

## Remaining acceptance

No clean-machine human installation, remote CI, OS image CVE scan, production load/availability benchmark, formal EDI conformance or production deployment has been performed. The ERP receipt ledger is process-local. Key-based masking is not general PII detection. SOAP/FTP/SFTP and broader EDI/schema scope remain unimplemented; see KNOWN_ISSUES.
