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

## Source follow-up after owner fixes

Observed in current source (runtime validation still tracked separately):

- SEC-02 outbound stable header now uses immutable message ID, with database row locking and state recheck. Mock restart durability limitation remains.
- SEC-03 corrected payload now passes into processor and is assigned after ReloadAsync.
- SEC-04 timeout exceptions are caught when caller cancellation is not requested; worker and API now both configure10-second timeout and no redirects.
- SEC-06 three-attempt cap now appears inside processing lock and retry endpoint.
- SEC-07 login and message submit null strings are guarded; mapping request/rule null values still need hardening.
- SEC-05 field100,000-character and serialized output2,000,000-character checks added. Output cap is checked after full allocation. Concatenation can still multiply repeated input references/separators before cap; owner notified to add per-rule and cumulative expansion bounds.

No runtime attack or concurrency result is implied by these source observations.

## QA acceptance follow-up

- API health request to http://localhost:5180/health during this review could not connect; no runtime API result is claimed from that attempt.
- Source review found preview null payload/sourceFormat, null mapping entries, partner null fields and numeric overflow can produce500 instead of controlled400. Backend notified for targeted validation; submit/login null guards already exist.
- Frontend owner addressed discovered top-level source-path rendering, retry button after exhausted attempts, stale logout state and added saved mapping selection for message submission. Browser acceptance still needs a real run.
- Mapping concatenation now builds through a bounded StringBuilder with100,000-character field cap and cumulative2,000,000-character serialized mapping budget; the earlier repeated-concat allocation bypass is addressed in source. No stress benchmark run by reviewer.
- XML/JSON are not type/namespace-preserving round trips: XML local names discard namespace URI/prefix; JSON null serializes xsi:nil but XML parser does not reconstruct null; empty arrays disappear when serialized as XML child properties; mixed-content text is dropped when elements exist. README states lossy scope. Tests should not imply lossless namespace preservation merely because namespaced input is accepted.
- CSV values beginning `=`, `+`, `-` or `@` are preserved, including when quoted. The application displays text and does not itself evaluate spreadsheet formulas. If CSV is later downloaded/opened in spreadsheet software, introduce an explicit spreadsheet-safe export mode rather than silently corrupting transformation data. No spreadsheet export feature was observed.
- EDIFACT and X12 remain unimplemented engine formats; fixture presence is not parsing support.
- Direct test reference SSH.NET2025.1.0 was found to have two high advisories on official NuGet; owner updated manifest2026.0.1. Final restored-graph audit pending. Earlier clean API audit did not cover this newly changed integration-test graph.

## Final source update from backend

Backend reports unit12/12 and current API/integration-test vulnerability scans clear; actual command evidence belongs to TEST_REPORT. Source now handles `xsi:nil=true` as JSON null and rejects ambiguous attribute local names. The earlier null round-trip limitation for xsi:nil has therefore been addressed. Namespace URI/prefix and mixed-content/empty-array lossiness remain. Source pending-message recovery was added; restart behavior still requires integration verification.

## Advanced mapping verification checkpoint

The advanced mapping source was reviewed after implementation. Date input uses a complete-calendar TryParseExact whitelist with explicit offset preservation/default UTC; output formats are whitelisted. Addition/multiplication use invariant decimal parsing with checked overflow. Boolean accepts exact lowercase true/false. Conditional JSON permits exactly three unique ordinal string keys, has100,000-character/depth4 bounds, and returns literal strings through ordinal equality. Configuration validation no longer executes rules against empty sample data, and duplicate/ancestor target paths are rejected. No arbitrary code or new dependency was introduced.

Root reported actual final commands at this checkpoint: `Test.cmd` passed63 backend unit tests,3 PostgreSQL integration tests,3 frontend unit tests,31 API smoke assertions and6 ERP tests; `E2E.cmd` passed5 real-browser tests in11.1seconds, including advanced mapping preview. Restart verification preserved26 messages and10 mapping versions. These are scoped observed test results supplied by the coordinating agent; the authoritative command details and artifacts remain in TEST_REPORT. They are not a penetration test, exhaustive fuzzing result or production security certification.
