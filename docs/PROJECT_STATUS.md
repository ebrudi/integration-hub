# Project status

Updated 2026-11-26. The local Phase II increment is implemented and regression-verified. All six services are healthy. UI http://localhost:4280; API http://localhost:5180. No public push, repository creation or project license decision has occurred.

## Reverified baseline

Seven original Git commits and six healthy services were inspected. Test.cmd and E2E.cmd passed: 63 backend unit + 3 integration + 5 frontend unit + 5 E2E + 31 API checks + 6 ERP checks = 113 tests/checks. This baseline is not the new total.

## Phase II implementation

- Versioned sixteen-type DAG workflows, bounded real execution, node results/history and visual canvas.
- Real RabbitMQ quorum queues, confirms, manual ACK, transactional outbox, retries, DLQ and generation-based deduplication/reprocessing.
- Fourteen bounded mapping operations including arrays/item rules and lookup tables; no arbitrary code.
- Structural EDI parsing/validation/JSON/XML/serialization for synthetic ORDERS D96A and X12 850 004010 profiles only.
- Partner editing/activation/associations/stats/history; two server-controlled local HTTP connection profiles and actual tests.
- Admin user lifecycle, immediate token revocation, production demo-account rejection and no default production administrator.
- Payload masking, audited role-controlled raw reveal, metadata-only SQL list projections and dashboard aggregation.
- Angular workflow/EDI/admin workspaces, persistent language/theme preferences, async polling, queue monitoring and CSV export.

## Evidence

Final Release build: zero warnings/errors. Backend unit: 199 passed; real PostgreSQL/RabbitMQ integration: 7 passed. Frontend unit: 11 passed; strict Angular build passed; Chrome E2E: 13 passed. Original API smoke: 31 passed; Phase II API smoke: 35 passed; production isolation: 9 passed; ERP runtime: 6 passed. Restart retained 69 messages, 29 mapping versions and workflow/user/partner/history records. Application containers are nonroot/read-only with all capabilities dropped. TEST_REPORT records commands, scope, earlier failures and evidence.

## Remaining scope

SOAP/FTP/SFTP, generic credential-bearing connector registry; six additional EDI types and formal conformance; namespace-URI-preserving XML roundtrip; full schema registry/XSD; production capacity/retention and OS image CVE assessment; remote CI; owner license/publication decisions. Partner workflow associations do not automatically trigger workflows. ERP mock receipts are process-local.

Read AGENTS.md, TEST_REPORT, NEXT_STEPS and phase-ii/OWNERSHIP.md to continue. PowerShell execution policy, host Node, Codex and other projects are untouched. Public synthetic development defaults already occur in Git history; production protections are independently tested.
