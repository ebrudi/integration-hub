# Backlog

Updated 2026-11-26. Acceptance evidence: TEST_REPORT and phase-iii reports.

## Verified local beta

- [x] Revalidate311 baseline checks; preserve existing data and original integration flows.
- [x] SOAP 1.1/1.2, WSDL inspection, faults, five HTTP verbs and bounded real local file adapters.
- [x] SFTP password/private key with mandatory host pin; AES-GCM runtime secrets.
- [x] Eight synthetic EDI profiles, new fixtures, structural editing/mapping/roundtrip.
- [x] Namespace/prefix/attribute/mixed/UTF infoset with declared lexical limits.
- [x] Scheduler cron/interval/timezone/lease/history/manual and real automatic execution.
- [x] Versioned JSON/XSD/CSV/EDI registry with actual workflow validation.
- [x] Batch replay20 with audit; retention persisted PreviewOnly, no deletion.
- [x] Final304 backend unit/9 integration/15 frontend unit/18 E2E and127 API/security/ERP checks.
- [x] Bounded measured performance, seven-service restart persistence, 28 real screenshots.
- [x] Source/license/docs/CI/beta-release preparation and meaningful local commits.

## Remaining acceptance

1. P0 OS image CVE gate: Grype DB download/init failed unexpected EOF; retry safely with a complete validated DB, scan all seven images, review fixes.
2. P0 Owner license/visibility/push decisions and observed remote CI. No publication approval has been inferred.
3. P1 Production provisioning/KMS/rotation/TLS/backups/restore, broker HA, retention enforcement and capacity/SLO evidence.
4. P1 Generic secure external connector registry/credential CRUD; binary/resume/archiving/stateful new-file watching.
5. P1 Full JSON Schema/cron/calendar support, schema-aware mapping and namespace-preserving legacy projection.
6. P1 Wider EDI grammars/conformance, event-triggered workflows, push monitoring and complete dynamic localization.
7. P2 Clean-machine human install and broader accessibility/representative load audit.
8. Housekeeping: generated partial public scanner DB remains ignored after automatic cleanup rejection; do not bypass the policy.

File ownership/changes: AGENT_REPORTS. Commands/failures: TEST_REPORT. Design decisions: ADR007/008 and ARCHITECTURE.
