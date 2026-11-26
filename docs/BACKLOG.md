# Backlog

Updated 2026-11-26. See TEST_REPORT for verified evidence and phase-ii/FEATURE_MATRIX for exact scope.

## Implemented acceptance scope

- [x] Preserve six-service MVP, XML/JSON/CSV delivery, authentication and original smoke scenarios.
- [x] Versioned DAGs and sixteen node handlers with real HTTP/mapping/branch/split/aggregate execution and history.
- [x] Quorum queues, confirms, ACK, atomic outbox, correlation, retries, bounded attempts and DLQ.
- [x] Real broker outage/recovery, duplicate envelope and corrected reprocess tests.
- [x] Safe arrays/item mapping and lookups; immutable versions and existing operations retained.
- [x] Two declared EDI profiles, synthetic fixtures, structural validation and roundtrip serialization.
- [x] Partner edits/activation/associations/stats/history; actual local connection tests.
- [x] User lifecycle/token revocation; production demo-user rejection.
- [x] Masking, role-controlled audited reveal and metadata-only projections.

## Next gates

1. P0 Local delivery gate passed: combined build, browser/API/ERP/restart evidence and reports; local stage commits recorded in RELEASE_PREPARATION.
2. P1 Explicit CSV row/column/cell allocation limits and adversarial allocation benchmarks; current overall input-size limit remains enforced.
3. P1 Namespace-URI-preserving XML model, schema registry, XSD and repeating-group roundtrip tests.
4. P1 Production provisioning, key/secret rotation, retention, operational alerts and capacity evidence.
5. P1 Secure connector registry/credential vault; local SOAP/SFTP tests with pinned host keys. FTP must be labelled unencrypted.
6. P1 Additional EDI profiles one declared version/type at a time.
7. P2 Event-triggered partner workflows, push monitoring, long-running recovery.
8. P0 Owner license/visibility approval, source/secret review, OS image CVE assessment and observed remote CI before publication.
