# Known issues and declared limits

Updated 2026-11-26. The runnable local beta is verified for explicit scope, not full production certification.

- OS vulnerability scan is **blocked/unverified**: Grype's public DB download ended unexpected EOF. No zero-CVE claim. See phase-iii/IMAGE_SCAN.md; package advisory scans are separate.
- Protocol profiles are fixed local mocks. No arbitrary external destination/credential CRUD, production KMS/HSM/rotation, general WSDL code generation or real HTTPS deployment. Master key is a protected separate local volume.
- FTP is unencrypted. File operations are bounded UTF-8 text in a flat sandbox; no binary/resume/archive/stateful new-file watcher. Scheduler can poll a configured file workflow, but it does not claim each new file exactly once.
- Eight EDI synthetic grammars are structural support, not complete EDIFACT/X12 or partner certification.
- The new ordered XML infoset preserves supported structure/encoding; XML parser normalization changes lexical quoting/entity spelling/line endings. Legacy mapping projection still loses namespace URI/prefix/mixed-content fidelity.
- JSON Schema is a strict keyword subset; XSD is self-contained with regex/assert/import/unbounded-occurrence restrictions; CSV columns are flat typed definitions. Associations are immutable references, not automatic message validation unless a workflow Validate/schemaId node is used.
- Scheduler has20 saved definitions, interval minimum 60seconds, a numeric five-field cron subset and366-day search. Missed periods coalesce; DST repeated wall times may both run. Lease/recovery is not distributed exactly-once or long-running orchestration.
- Partner workflow relations do not automatically trigger on submission. Monitoring polls; metadata export is current-page CSV.
- Retention is persisted **PreviewOnly**, with eligibility counts and no data deletion.
- Broker DLQ includes historical envelopes after DB recovery; current actionable DB failures differ. Polling consumers may show zero subscriptions.
- External exactly-once side effects require durable recipient idempotency. ERP receipts are process-memory; restarting the mock loses that ledger.
- Static UI labels/preferences support EN/TR; dynamic diagnostics/statuses, date formatting and native file-picker strings are not fully localized.
- Logout clears the client token; password/role/status changes revoke subsequent requests. No SSO/refresh-session registry/self-service recovery.
- Public synthetic defaults remain in examples/history. Production rejects demo identities and known public signing defaults; retained non-demo accounts and private deployment secrets require explicit review.
- Remote CI, clean-machine human install, production load/HA/TLS/backups/restore and complete OS-image security review remain open.
- Automatic approval policy rejected cleanup of generated ~3.6GB public scanner scratch under artifacts/grype-db. It remains ignored; no bypass was attempted.
- License/publication/push/tag decisions remain with the owner. No remote or final source LICENSE was created.

Actual corrected bugs and test evidence: TEST_REPORT; continuation: NEXT_STEPS.
