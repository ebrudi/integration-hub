# ADR 0010: Explicit, bounded content retention

Status: accepted for local beta, 2026-11-26.

Retention must preserve duplicate-processing protection and useful audit evidence. Deleting a successful message row would remove its idempotency identity; automatically sweeping live data would also exceed the intended operational authorization.

The implementation offers Admin-only dry-run previews and a separately configured execution gate, disabled by default. A process-local HMAC binds a ten-minute approval to the actor, policy, cutoff and at most fifty record IDs. Execution requires an exact confirmation, rechecks policy and eligibility under a transaction, locks rows, audits the operation and prevents replay. Restart invalidates approvals. No background cleanup job exists.

Eligible successful message payload/output/error and old history are erased logically. Message identity, status and idempotency metadata remain. Terminal workflow output and node results are cleared while execution references remain. Pending, failed and dead-lettered messages and unpublished outbox work are protected. Old terminal failed workflow content can be eligible; this differs from failed messages.

This is content minimization, not legal full-record erasure. Audit, source/target metadata, broker envelopes and separately retained backups are outside the erasure scope. Key rotation, distributed approval storage, automated retention and legally mandated erasure require separate designs. Positive execution tests use isolated synthetic databases only.
