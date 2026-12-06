# Roadmap

Updated 2026-11-27. The local beta and production/enterprise ambitions have separate acceptance gates.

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

Exact counts/evidence: TEST_REPORT. Current gates: RELEASE_READINESS. Apache-2.0 is selected; public push remains subject to final release gates.

## Phase V verified increment

Saved mapping load/ID feedback, named mapping/connection/schema choices, session workflow drafts and actual workflow-to-monitor identity pass regression.579 tests/checks,67 genuine PNGs and7 healthy patched services. Existing81 mapping versions and65 ERP receipts are preserved. Advisory DB authenticity and all7 exact deployed-image scans now PASS within feed scope;0Critical/0High. Owner author/historical-screenshot privacy, helper-log cleanup, final license and publication remain BLOCKED; hosted CI remains NOT TESTED.
