# Project status

Updated 2026-11-26. Local v0.1.0-beta implementation is verified for the declared scope: **473 passing tests/checks**, seven healthy services, sixteen workflow types, fourteen mapping operations, eight synthetic EDI profiles and 28 real screenshots. UI http://localhost:4280; API http://localhost:5180. Container OS vulnerability scanning remains blocked; no public release, push, tag or final project license decision occurred.

## Preserved baseline and delivery

The original clean ten-commit/15-screenshot/six-service Phase II baseline was inspected and all 311 tests/checks rerun successfully before existing feature edits. Existing database/history were preserved through additive Operations migrations and restarts.

Delivered: six real local protocol profiles (five HTTP verbs, SOAP 1.1/1.2 WSDL/Echo/Fault, FTP, pinned SFTP password/private key); AES-GCM credentials with separate key/trust volumes; eight scoped EDI profiles with visual editing/mapping; ordered XML infoset roundtrip; cron/interval scheduler and durable run history; immutable JSON/XSD/CSV/EDI registry with actual workflow schemaId validation; bounded batch replay/audit search and preview-only retention; UI focus mode, responsive/i18n/theme fixes.

## Actual evidence

Final suites passed: 304 backend unit, 9 real integration, 15 frontend unit, 18 Chrome E2E, 31 original API, 35 Phase II API, 46 Phase III API, 9 isolated production and 6 ERP checks: 473 total, with no skipped/flaky final tests. Builds passed with zero backend warnings/errors; strict Angular output is 644523 JS bytes. Sixty desktop theme/language combinations and 15 mobile views passed without overflow/API/page errors.

Restart retained 106 messages, 47 mapping versions, workflow/user/partner/schema/schedule/history/retention data and working encrypted/pinned SFTP access. Small measured API p95 was 24.34ms; eight broker jobs completed in 2.597s. See TEST_REPORT and phase-iii/PERFORMANCE for exact constraints, commands and local evidence.

## Open release gates and limits

OS-image scan failed to initialize its public advisory DB (unexpected EOF), so no CVE result is claimed. Remote CI, clean-machine human installation, production load/HA/backup/TLS/KMS/retention enforcement remain unverified. Connectors are fixed local text-transfer profiles; generic external credential/profile CRUD, binary/resume/stateful file watching are deferred. Schema/cron are bounded subsets; legacy mapping XML remains a local-name projection separate from the new infoset. EDI is synthetic structural grammar support, not certification.

Public synthetic defaults remain in Git history; production rejects demo identities/public signing defaults. A generated partial public scanner DB (~3.6GB) remains ignored under artifacts/grype-db because automatic approval policy rejected its cleanup. No bypass or app-volume deletion occurred.

Actual agents/files are in AGENT_REPORTS; continuation is in NEXT_STEPS. Project/global tools/Codex/other applications were preserved.
