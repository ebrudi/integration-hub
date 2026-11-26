# Backlog

Updated 2026-11-26. See product/ACCEPTANCE.md for original acceptance contract and TEST_REPORT.md for actual evidence.

## Verified first MVP

- [x] Compose six-service startup with health checks and loopback publishing.
- [x] JWT login and server-enforced Admin/Developer/Operator/Viewer roles.
- [x] Safe bounded XML/JSON/CSV with BOM/null/decimal/special-character regressions.
- [x] Stored messages, correlation IDs, histories, search/filter/pagination and real dashboard.
- [x] Local XML→JSON→ERP delivery and durable message ID receipt.
- [x] Safe visual mapping, actual pointer drag, preview, immutable versions and execution.
- [x] Corrected failed-message retry, maximum attempts, backoff, Pending recovery and duplicate protection.
- [x] Backend/frontend builds, unit/integration/Chrome E2E/API/ERP checks and real screenshots.
- [x] Bilingual setup/API docs, security review, dependency license declarations and release preparation.

## Completed increment — bounded mapping rules

- [x] Date format allowlist, checked arithmetic, boolean conversion and strict declarative conditionals.
- [x] Pure rule-configuration validation permits saving data-dependent rules without sample data.
- [x] Source-field editing exposes multi-source concatenation in UI source (browser verified).
- [x] New engine/API/browser tests passed against updated containers; actual JSON source-type labels are verified.

## Prioritized enterprise work

1. P1 RabbitMQ durable outbox/consumer acknowledgement, recovery and DLQ; test broker restart and poison messages.
2. P1 Workflow definitions/validation/versioning/execution history and functional node designer.
3. P1 Full partner edits/activation, mapping/workflow relations and secure connection management.
4. P1 User lifecycle/settings/key/secret management and explicit audit retention/redaction policies.
5. P1 Explicit EDIFACT ORDERS D96A/X12 850 004010 grammar support with conformance/error cases; no generic EDI claims.
6. P2 SOAP/FTP/SFTP/webhook connectors tested only against local synthetic services.
7. P1 Schema registry, full mapping tree/array operations and complete EN/TR localization.
8. P1 SQL dashboard aggregation, volume/load/retention tests and container OS/security hardening.
9. P0 Before publication: final owner license/visibility approval, source/secret review and observed remote CI.
