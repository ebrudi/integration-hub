# Manual retention operation

Default configuration: RETENTION_EXECUTION_ENABLED=false. The API supports Admin-only previews while execution is disabled. Settings/capabilities report this gate; no automatic data cleanup runs.

1. GET /api/operations/retention/capabilities as Admin.
2. POST /api/operations/retention/preview with {"batchLimit":20}.
3. Inspect returned IDs, kinds, statuses and timestamps; no payload is returned. Review policy/cutoff.
4. Only in an explicitly approved environment, enable execution and obtain a new preview.
5. POST /api/operations/retention/execute with its approvalToken and exact confirmation "ERASE APPROVED CONTENT".
6. Check counts, skipped records and audit. Replay, expiration, actor/policy changes require a new preview.

Plans last10minutes, contain at most50 IDs and are invalid after API restart. SQL transactions, row locks and per-plan advisory locking protect atomicity/replay. Eligibility is rechecked. Stale/locked candidates are skipped. Failure rolls back content changes; execution-request audit remains.

Successful old message payload/output/error/history and old terminal workflow output/node results are eligible. Message IDs, statuses, idempotency keys, definitions and audit remain. Pending/failed/dead-lettered messages and unpublished outbox work are excluded. Terminal failed workflow content is eligible, a distinct rule from failed messages. This is not a full-record deletion or legal erasure tool, nor does it prune broker envelopes or backups.

Two real isolated PostgreSQL tests cover dry-run, disabled gate, exact confirmation, batch limits, policy changes, logical erasure, protected work, preserved identities and replay. Signer unit tests cover tampering, actor binding, expiry/restart and bounds. Positive API execution is verified only in the unique synthetic clean-install fixture; main execution remains disabled. See [ADR](../adr/0010-bounded-retention.md).
