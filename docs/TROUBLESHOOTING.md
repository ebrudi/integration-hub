# Local troubleshooting

Use [TEST_REPORT](TEST_REPORT.md) for executed evidence and [KNOWN_ISSUES](KNOWN_ISSUES.md) for remaining scope. Preserve global tooling, PowerShell policy, other projects and all persistent project data.

| Symptom | Check / action |
|---|---|
| Docker unavailable | Use Start.cmd/Test.cmd/E2E.cmd; they resolve the standard Docker executable process-locally. Docker Desktop must be running. |
| .ps1 execution blocked | Use .cmd or supported interactive/Node commands. Do not change/bypass policy. |
| Angular rejects host Node | Build through the pinned Docker Node22 scripts. Do not globally upgrade the host. |
| Port4280/5180 busy | Inspect ownership. Do not stop another project automatically. |
| Old UI | Rebuild via Start.cmd and reload; source changes do not update an existing image. |
| Demo password override has no effect | Stored hashes persist. Use the existing seeded password and Admin reset; deleting volumes is not password management. |
|401 after password/role/status change | Expected for stale tokens. Sign in again with current active account credentials. Demo identities are blocked outside Development. |
|403 | Check backend policy: Write=Admin/Integration Developer; Operate also includes Operator. Users/audit/retention require Admin. Viewer cannot inspect payloads. |
|429 during scripts | Run suites sequentially and wait for the real window. Keep login/API/concurrency limits enabled. |
|Production override cannot start | It requires private production signing key and non-demo provisioning; it is not a complete production deployment. Do not reuse public defaults or disable guards. |
|202 but no delivered message | Inspect history, outbox/queue state and API/worker/broker/ERP health. Acceptance is not delivery success. |
|Broker consumers=0 | BasicGet polling has no long-lived registered consumer; inspect actual progress and health. |
|DB/Broker DLQ mismatch | Database state is current actionable work; broker envelopes include historical generations. Replay does not purge evidence. |
|Retry unavailable | Check Failed/DeadLettered status, asynchronous flag and attempt budget. Correct malformed data rather than retrying unchanged parse failures. |
|Workflow400 | Check one Start, reachable End, DAG, branch labels, string config keys, immutable mapping IDs and selected local profiles. |
|WorkflowInterrupted/TimedOut | Inspect bounded execution history. Explicitly rerun only after reviewing effects; distributed arbitrary replay is not implemented. |
|Connector502 | Check protocol-mock health, preserved encrypted secret/key/trust volumes and selected operation. Messages deliberately avoid exposing credentials. |
|SFTP host-key failure | Preserve/review the provisioned trust and mock data volumes as a pair. Never accept any host key or disable verification. Intentional key replacement needs a controlled reprovisioning plan. |
|Credential decryption failure | The ciphertext and separate master-key volumes must belong together. Wrong keys/tampering fail closed. Do not replace keys or delete data as an automatic repair. |
|File rejected | Use one ASCII leaf name, no '..'/directories; text content at most 1 MB, lists at most 100. Binary transfers and remote directories are unsupported. |
|FTP warning | Expected: FTP is plaintext, confined to the synthetic Docker sandbox. Use SFTP when demonstrating encrypted transport. |
|SOAP Fault displayed inside HTTP 200 connector response | Inspect result.statusCode/fault: the API delivered an operation result, not a promise the remote operation succeeded. Workflow nodes treat faults as failures. |
|WSDL rejected | Only self-contained synthetic WSDL 1.1 with Echo/Fault is supported. Imports/includes and arbitrary client generation are disabled. |
|HTTP headers rejected | Use only the documented allowlist; user Authorization/Host/Cookie are prohibited. POST retries require an explicit idempotency key. |
|Array/lookup rejected | Check JSON-string configuration, duplicate/unknown fields,200 items, depth4 and2000 work bounds. Lookup keys are exact ordinal strings. |
|EDI rejected | Use one of eight explicit synthetic profiles, correct ISA widths/separators/terminators/counts/references and that profile's body grammar. Relabelling850 as810 is invalid. |
|XML mapping changes prefixes/mixed content | Legacy business mapping remains a local-name projection. Use the separate XML infoset workspace/API for supported namespace/mixed-content roundtrip. |
|XML infoset HTTP 413 | JSON/base64 expansion counts toward the 1.1 MB HTTP cap even if raw XML fits codec input. Use a smaller example; do not remove global limits. |
|XML serialization differs lexically | Quote style, entity spelling, declaration whitespace and parser-normalized line endings are not byte-lossless. See EDI_XML fidelity limits. |
|Schema validates with valid=false but HTTP 200 | Expected result contract: read valid/errors. HTTP 200 only means validation executed. |
|Schema definition rejected | JSON supports documented keywords only; XSD imports/pattern/assertions/unbounded or excessive occurrences are forbidden. CSV/EDI use their exact declared schema shapes. |
|Schedule does not fire | Confirm enabled, nextRunAt/timezone, immutable workflow availability, API health and five-second polling. Review runs/failure state and existing lease. |
|Cron rejected/no next time | Use numeric five-field syntax. No seconds/names/special operators; next occurrence must fall within366 days. Interval is 60..86400 seconds. |
|Schedule409 | Limit is20 total schedules or a run is already leased. Reuse existing disabled schedules for manual demos; do not delete databases to free capacity. |
|Retention value saved but records remain | Intended: PreviewOnly. No automatic deletion is implemented or authorized. |
|Partner workflow association does not start a flow | Association metadata is not an automatic event trigger. Use manual/scheduled workflow execution. |

Connector settings are fixed local profiles, not a generic external credential registry. Encrypted local volumes do not replace production KMS/key rotation/backup/restore. Package scans do not cover all OS image vulnerabilities. No step requires public publication, paid activation, global changes or volume deletion.
