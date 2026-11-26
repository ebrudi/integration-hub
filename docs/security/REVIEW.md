# Interim source security review

Reviewed 2026-11-26 during active implementation. This is a source review, not a penetration test or production-readiness certificate. Owners were notified directly; remediation status must be rechecked against final code and actual tests.

## Observed controls

- API JWT validation explicitly checks issuer, audience, lifetime and signing key; signing key missing or shorter than 32 characters aborts startup.
- Server policies distinguish Write (Admin/Integration Developer), Operate (also Operator), Admin and authenticated reads.
- XML reader prohibits DTD and disables resolver; document character and recursive conversion depth limits exist.
- JSON depth limit 64; input character cap 1,000,000; mapping rule cap 200 and target depth cap16; fixed operation switch has no arbitrary code execution.
- PBKDF2-SHA256 password hashing uses random salt, 210,000 iterations and fixed-time comparison.
- ERP destination is administrator configuration, not request supplied; HTTP redirects disabled and 10-second timeout configured in API.
- Frontend bearer token lives in memory; payload/error template interpolation is escaped. No raw HTML rendering observed.
- Unique database idempotency index; new row lock around processing and stable ERP Idempotency-Key header appeared after feedback. Runtime concurrency behavior remains untested.

## Actionable findings reported

| ID | Severity / state at review | Evidence and required action |
|---|---|---|
| SEC-01 | High dependency finding; remediation pending | Actual API NuGet audit found Microsoft.OpenApi 2.0.0 vulnerable to GHSA-v5pm-xwqc-g5wc. Pin compatible patched 2.7.5+ and rebuild/re-audit. No untrusted OpenAPI parsing endpoint observed, so remote exploitability here is not demonstrated. |
| SEC-02 | High integrity risk; partially addressed | Original ERP POST lacked idempotency header; processor now adds stable Idempotency-Key. Mock must enforce deduplication, and restart persistence/atomicity need explicit limitations and tests. |
| SEC-03 | Medium reliability; pending | Processor ReloadAsync overwrites retry endpoint corrected payload unless persisted/applied after reload. Add corrected-payload retry test. |
| SEC-04 | Medium reliability; pending | HttpClient timeout may throw OperationCanceledException while processor excludes it from catch; finally may save Processing with no retry. Distinguish caller cancellation from delivery timeout and test. |
| SEC-05 | Medium resource risk; pending | 200 mapping rules can deep-clone a nearly 1MB object repeatedly. Bound generated output and cumulative mapping expansion, not only input size/rule count. |
| SEC-06 | Medium reliability; pending | Manual retry has no max-attempt check in snapshot; concurrent failed retries could consume extra attempts after row lock. Enforce state and maximum attempts inside lock. |
| SEC-07 | Low validation issue; pending | Non-nullable JSON DTO strings/lists can still receive explicit null and are dereferenced. Reject malformed/null values with controlled 400 instead of generic500. |
| SEC-08 | Operational limitation | Dashboard materializes all message summaries and list responses include full payload/output. Aggregate in database, project summary DTOs, add retention and response bounds for realistic scale. |

## Actual dependency audit commands

`dotnet list IntegrationHub.slnx package --vulnerable --include-transitive --no-restore` returned exit0 with no projects while solution was empty. This is **not** a passed audit.

Then explicit API, Infrastructure and Worker project audits with the same flags completed (combined exit0):

- API: Microsoft.OpenApi 2.0.0, High, GHSA-v5pm-xwqc-g5wc.
- Infrastructure: no known vulnerable packages reported by configured sources.
- Worker: no known vulnerable packages reported by configured sources.

NuGet reporting exit0 does not mean no findings. Results describe restored graph at review time; later package changes require fresh audit. No npm or image audit was run by this agent.

Advisory source: [Microsoft.OpenApi circular-reference process termination](https://github.com/advisories/GHSA-v5pm-xwqc-g5wc), patched 2.x line starts2.7.5.

## Remaining verification

Authenticated API tests for401/403/400, production demo seeding exclusion, XML attack payload tests, concurrent idempotency/retry tests, timeout recovery and controlled output expansion are still required. Connection encryption cannot be assessed before a connection management feature exists. RabbitMQ/DLQ and enterprise user lifecycle must remain documented roadmap items until implemented and tested.

## Follow-up audit

After direct Microsoft.OpenApi 2.7.5 pin appeared and assets were restored by implementation owner, explicit API audit was rerun:

`dotnet list src/IntegrationHub.API/IntegrationHub.API.csproj package --vulnerable --include-transitive --no-restore`

Exit0; no known vulnerable packages reported by configured sources. SEC-01 dependency finding is remediated in this package snapshot; build/runtime compatibility still belongs to backend verification. Do not treat this as an image or npm audit.

Additional observed limitation: ERP mock deduplicates with an in-memory dictionary protected by a lock. This prevents concurrent duplicate submissions during one process lifetime, but receipts/deduplication are lost on restart. Durable exactly-once delivery is not guaranteed.

Additional owner feedback: Worker initially used default HTTP redirect/timeout policy, unlike API. Backend notified to align both policies. Keep SEC-02, SEC-03..07 pending until concrete follow-up review/tests.
