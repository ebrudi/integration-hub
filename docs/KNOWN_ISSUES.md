# Known issues and declared limits

The local MVP is runnable and verified; this file deliberately distinguishes it from the complete enterprise roadmap.

- RabbitMQ is provisioned and healthy but has no application publisher/consumer/outbox or broker DLQ. The independent worker polls durable PostgreSQL state, recovers Pending messages and retries delivery failures with bounded backoff. Failed-message monitoring is not a RabbitMQ dead-letter queue.
- Workflow designer/execution/versioning, connection manager, SOAP/FTP/SFTP/webhook adapters and EDI parsing remain unimplemented. EDI fixtures identify illustrative ORDERS D96A and 850 004010 data; no implemented standard conformance is claimed.
- Partners support create/list, not full edit/inactivate/associations. Users are Development-only seeded accounts; enterprise user administration, password reset, refresh/revocation and full settings management are pending.
- Localization is partial English/Turkish. Schema field discovery supports bounded nested paths, but full schema registry, tree editing and target-array iteration are pending.
- XML uses a documented canonical local-name projection; namespace URI round-trip, mixed content and general schema-aware typing are not lossless. Ambiguous sibling/attribute local names are rejected; xsi:nil is handled. CSV output requires flat object arrays. BOM-aware bounded XML/JSON/CSV paths are tested.
- Mapping rules are declarative and bounded. Source array indexes work; wildcard/per-item array mapping and literal dots in names are not supported. The twelve-operation date/arithmetic/conditional increment is verified; advanced schema/array capabilities remain out of scope. Authoritative results are in TEST_REPORT.
- ERP mock receipts/idempotency are process-memory only. Restarting the mock loses its ledger. Exactly-once external side effects are not guaranteed; production connectors require a durable recipient ledger and operational recovery policy.
- Dashboard aggregates currently materialize message metadata in memory; high-volume SQL aggregation/retention/performance engineering remains backlog. Recorded latency is a tiny local smoke baseline.
- JWTs remain valid until expiry after client logout; payload access is shared by demo roles per documented policies. Production needs stricter retention/access review, secret/key lifecycle, TLS, backups and monitoring.
- Package vulnerability and license declaration checks were run. Container OS CVE scanning, production load tests and remote GitHub Actions have not been executed. No production certification is claimed.
- Project license and public GitHub creation/push/release require owner approval. No final LICENSE file or remote is configured.

Resolved environment failures (Docker PATH, PowerShell script execution restriction, initial registry/TLS/DNS timeouts, UTF-8 BOM parsing and numeric overflow) are retained as chronology in TEST_REPORT. No global configuration or security policy was changed.
