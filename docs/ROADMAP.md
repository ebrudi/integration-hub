# Roadmap

Updated 2026-11-26. The local beta and production/enterprise ambitions have separate acceptance gates.

| Area | Local delivery | Remaining |
|---|---|---|
| Foundation |Preserved modular .NET/Angular/RBAC/migrations|Production owner lifecycle/SSO/key rotation |
| Workflow/messaging |16 types,14 safe mapping ops, actual outbox/confirm/ACK/retry/DLQ/replay|Event triggers, distributed orchestration, broker HA and durable recipient recovery |
| Protocols |Fixed HTTP/SOAP/FTP/pinned password/keySFTP, encrypted key-provider boundary|General connector/credential registry, binary/resume/archive/watcher, deployed KMS |
| EDI/XML |8 synthetic D96A/004010 profiles; separate ordered infoset|Broader partner grammar, certified conformance, namespace-aware legacy mapper |
| Scheduler/schema |Bounded cron/interval/timezone/leases and 4schema kinds; cron/CSV audit fixes|Full standards/calendars and scale |
| Operations |Audited batch replay, default-disabled signed manual content retention|Legal full erasure, backup/broker retention, automated approved policies |
| Recovery |Encrypted bounded backup/isolated restore and local TLS rehearsals|Production full-state/offsite DR, RPO/RTO and public certificate lifecycle |
| UX |Keyboard/busy/preview/focus fixes, real multi-theme/language/browser evidence|Full dynamic diagnostics/localization and assistive-technology certification |
| Release |Independent audit, actual tests/screenshots/notices/local CI definition|OS image scan blocked, owner privacy/license/publication decisions, observed hosted CI |

Exact counts/evidence: TEST_REPORT. Current gates: RELEASE_READINESS. No source LICENSE, public push or paid service has been authorized.
