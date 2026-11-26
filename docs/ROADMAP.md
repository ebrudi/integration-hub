# Roadmap

Updated 2026-11-26. Local beta acceptance is distinct from production/enterprise completion.

| Area | Verified local delivery | Remaining |
|---|---|---|
| Foundation |Preserved MVP/RBAC/revocation/additive migrations|Production owner/secret rotation/recovery |
| Workflow |16 types, DAG designer/executor, protocol retry/idempotency, immutable schema validation|Event triggers and distributed long-running orchestration |
| Messaging |Real outbox/quorum/confirm/ACK/retry/DLQ/dedup/replay|Sustained capacity, broker HA and durable recipient guarantees |
| Protocols |Six local HTTP/SOAP/FTP/SFTP profiles, encrypted credentials/pinned host|General external registry/vault, TLS deployment, binary/resume/archive/watchers |
| EDI |Eight D96A/004010 synthetic profiles, edit/map/roundtrip|Broader partner grammars and formal standards validation |
| XML/mapping |14 safe rules, arrays/lookups; separate ordered namespace infoset|Lossless legacy projection, XSD/schema-aware mapper and richer visual arrays |
| Scheduler/schemas |Intervals/cron/timezone/leases/history; immutable four-kind registry|Full cron/calendars/JSON Schema, production scheduler operations |
| Operations |Batch 20/audit/search/queues, retention settings/preview|Retention enforcement, push events and scale |
| UX |28 actual PNGs, 60 desktop combinations/15 mobile, EN/TR preferences|Full dynamic diagnostics/status/date localization and broader accessibility audit |
| Release |473 checks, measured smoke performance, docs/notices/CI definition|OS scan blocked, remote CI/capacity/backup proof, owner license/publication |

Next priority: resolve public advisory DB initialization and review all images, then production operational design and secure generic connectors. No final license/public push is authorized. Commands/evidence: TEST_REPORT; decisions: ARCHITECTURE/ADRs; ownership: AGENT_REPORTS.
