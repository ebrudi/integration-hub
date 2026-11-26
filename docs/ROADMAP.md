# Roadmap

Updated 2026-11-26. Phase II is an incremental delivery; full enterprise scope remains open.

| Area | Implemented locally | Remaining |
|---|---|---|
| Foundation | Existing MVP, additive migrations, RBAC, production demo rejection | Production provisioning/key rotation/operations |
| Workflow | 16 types, visual DAG, versioning, validation, bounded execution/history | Event triggers, distributed long-running orchestration |
| Messaging | RabbitMQ outbox/confirm/ACK, retries/DLQ, dedup/reprocess | Capacity tuning, external durable receipt guarantees |
| Mapping | 14 operations, arrays/lookups, visual trees/import/export | Full schema registry, namespace-URI roundtrip, XSD |
| EDI | Two synthetic structural profiles | INVOIC/DESADV/ORDRSP, X12 810/856/997, formal conformance |
| Partners/admin | Edits/activation/associations/stats/history; user lifecycle/revocation | Automatic partner workflow launch, retention/recovery |
| Connections | Two server-controlled local HTTP profiles/tests | Registry/credential vault, SOAP/FTP/SFTP, inbound webhooks |
| UX/monitoring | Canvas, EDI/admin, themes/languages, polling/queues/CSV | Push events, large-volume UX, diagnostic localization |
| Release | Local evidence/screenshots/docs/licenses/CI definition | OS image CVEs, capacity tests, remote CI, owner license/publication |

Final regression and clean commits precede protocol expansion. No public push or final project license is authorized.