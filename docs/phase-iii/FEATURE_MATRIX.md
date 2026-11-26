# Local beta scope

Date2026-11-26. See TEST_REPORT for final actual evidence; this matrix does not assert production readiness.

| Area | Implemented | Declared limit |
|---|---|---|
| Workflow |16 types, immutable DAGs, real execution/history, protocol/EDI/schema nodes |Manual/bounded scheduled execution; no long-running distributed orchestration |
| Mapping |14 declarative operations, arrays/lookups, visual trees/preview/import/export |Legacy XML projection and schema input limits remain; no arbitrary code |
| HTTP |GET/POST/PUT/PATCH/DELETE, allowed headers/query, body/status, bearer profile, timeout/retry |Fixed local destination; no general credential/profile CRUD |
| SOAP |1.1/1.2, self-contained WSDL inspection, Echo/Fault request/response |Synthetic operations only, no arbitrary WSDL/imported service tooling |
| FTP |List/filter/upload/download, workflow/scheduler invocation, history |Explicitly unencrypted local sandbox; bounded UTF-8 files |
| SFTP |Password/ECDSA private key, mandatory host pin, transfers/history |No binary/resume/rename/archive/stateful new-file watcher |
| Credentials |AES-GCM ciphertext and separate random master key/trust volumes |Local key file, not external KMS/HSM/rotation/vault |
| EDI |D96A ORDERS/INVOIC/DESADV/ORDRSP;004010 850/810/856/997; edit/map/roundtrip |Eight declared synthetic grammars; no certification/full standards claims |
| XML |Ordered infoset, namespaces/prefixes/attrs/mixed/repeated/empty/UTF encodings |Separate opt-in model; XML parsing normalization is not lexical losslessness |
| Scheduler |Intervals/cron/timezone, toggle/trigger/history, leased restart recovery |20 saved schedules,60-second minimum interval, numeric five-field cron subset |
| Schemas |Immutable registry/relations/import/export/preview/validation; workflow schemaId |JSON subset; self-contained bounded XSD; flat typed CSV; declared EDI profiles |
| Operations |Queue/DLQ/retry/search, batch20 with audit, audit search, retention settings |Retention PreviewOnly; current-page CSV export; polling rather than push |
| Identity/UX |Four server roles, revocation, masking, theme/language preferences |No SSO/refresh-session registry; server diagnostics/statuses partly English |
| Release |Local tests/demos/performance/screenshots/CI definition/notices |Public push, owner license choice, remote CI and production operations pending |
