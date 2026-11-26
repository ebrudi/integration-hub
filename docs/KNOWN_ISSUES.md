# Known issues and declared limits

Updated 2026-11-26. Phase II builds on the preserved MVP. These limits are not completed requirements.

- EDI supports only two bounded synthetic structural profiles: ORDERS D96A and X12 850 004010. INVOIC/DESADV/ORDRSP/810/856/997 and full standard certification remain open.
- Connections are two server-controlled local HTTP profiles. A credential-bearing registry, SOAP, FTP, SFTP and authenticated inbound webhook infrastructure are absent. Host-key validation has not been disabled.
- Partner workflow association is stored/viewable, not an automatic submission trigger. Workflow runs are manual bounded DAGs; scheduling and distributed long-running orchestration are absent.
- XML canonical projection uses local names. Namespace URI roundtrip, mixed content and general schema-aware typing are not lossless. Mapping arrays/lookups are supported within explicit limits; full schema registry/XSD is absent.
- CSV requires flat output objects. Overall input/output limits exist; finer early CSV row/column/cell allocation limits and adversarial memory benchmarks remain backlog.
- Broker DLQ depth includes historical envelopes after corrected DB reprocessing. Current actionable dead-letter count comes from PostgreSQL. Queue consumers may display zero because the worker uses manual-ACK polling.
- At-least-once broker delivery uses application deduplication. ERP mock idempotency receipts are process-memory only and do not provide durable distributed exactly-once side effects.
- Most static UI text is bilingual; backend diagnostic messages and some data/status identifiers remain English. Preferences persist locally; JWT is not persisted.
- Current-page CSV report export is not an unbounded server-wide export. Monitoring uses polling, not server push.
- Logout clears the client token but does not revoke it server-side; role/status/password changes revoke subsequent requests through security versions.
- Public synthetic demo credentials/signing defaults exist in examples and historical commits. Production rejects demo accounts and public signing defaults; initial non-demo owner provisioning and private secret/key lifecycle remain deployment work.
- Production TLS, backups/restore, retention, broker/vhost isolation, capacity evidence and OS image CVE scan remain open. Package audits do not establish image security.
- Remote GitHub Actions has not run. No project license, public repository, push or release is authorized.

Resolved test failures and actual verification are in TEST_REPORT. No global execution policy, Node, Codex or other project was changed.