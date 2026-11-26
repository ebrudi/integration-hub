# Local troubleshooting

Use [TEST_REPORT](TEST_REPORT.md) for executed checks and [KNOWN_ISSUES](KNOWN_ISSUES.md) for scope. Do not change global tooling, PowerShell policy, other projects or persistent data to solve a local failure.

| Symptom | Check / action |
|---|---|
| Docker command unavailable |Use scripts/Start.cmd, Test.cmd or E2E.cmd; launchers resolve the standard executable process-locally. Start Docker Desktop if unavailable. |
| PowerShell blocks .ps1 |Use .cmd or supported interactive/Node commands. Preserve policy; do not bypass it. |
| Angular host build rejects Node |Use pinned Docker Node 22 via project scripts. Existing host Node 20 supports portable smoke/Playwright, not the Angular build. |
| Port4280/5180 busy |Inspect the owning process. Do not stop another project automatically; resolve the conflict explicitly. |
| Old UI after source change |Rebuild through Start.cmd and reload. Source changes do not update an existing image automatically. |
| DEMO_PASSWORD change does not change login |Existing database hashes survive. Sign in with the seeded password and use Admin reset; do not delete volumes. |
|401 after account edit/reset |Expected for a stale JWT. Sign in again with an active account and current credentials. Development demo accounts are denied outside Development. |
|403 on a button/API |Check role policy: Write=Admin/Integration Developer; Operate also includes Operator. Users/audit require Admin. Viewer has no payload inspection. |
|Production startup rejects signing key |A development-only- prefixed key is intentionally blocked. Private key/user provisioning and production review are required; do not disable the guard. |
|Async202 but no final delivery |Inspect message history, /api/queues, outbox pending state, API/worker/broker health and local ERP.202 means persistence/acceptance, not delivery success. |
|Broker consumers show0 |BasicGet polling does not register a persistent consumer. Check message progress/outbox and health before concluding the worker stopped. |
|DB dead letters differ from broker DLQ |DB counts current DeadLettered state; broker queues retain historical events. Replay changes database generation and does not erase broker history. |
|Retry not available |Check status and three-attempt budget. Use authorized asynchronous reprocess where supported; correct invalid payloads rather than repeating parse errors. |
|Workflow400 |Inspect validation issues: one Start, End, DAG/reachability, branch labels, known config keys, immutable mapping ID and local profile only. |
|Workflow429 |Four per-process execution slots or rate limit may be occupied. Wait for bounded runs to finish; do not remove limits. |
|WorkflowInterrupted |A persisted run exceeded the stale recovery window after interruption. Inspect evidence before an explicit new run; arbitrary distributed replay is not implemented. |
|Array/lookup mapping rejected |Check JSON-string configuration, duplicate/unknown keys, item/rule counts, depth 4 and 2000 work limits. Lookup uses exact ordinal keys/strings. |
|EDI rejected |Only two synthetic profiles are supported. Verify fixed ISA widths, separators, final terminators, envelope counts/references and profile grammar. |
|XML round trip changes namespaces |Current projection uses local names; namespace URI/prefix fidelity is not implemented. |
|Connection test fails |Only server-configured local ERP orders/health profiles exist. Check ERP health/configuration; arbitrary external URLs are intentionally rejected. |

No troubleshooting step requires public publication, paid service activation, a license choice or deleting database/broker volumes.


