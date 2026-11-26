# ADR 006: Transactional outbox and RabbitMQ quorum queues

Status: accepted locally, 2026-11-26.

An async submission commits the message and outbox in one PostgreSQL transaction. Persistent mandatory publications wait for confirms. The worker manually acknowledges only after committed processing. Retry and dead-letter publication also use outbox records. Durable quorum queues with at-least-once dead-lettering preserve the 10/20-second retry path during broker interruptions.

Transport is at least once. Message generation, attempt and state checks suppress duplicates, including old envelopes after corrected reprocessing. Three application attempts are distinct from infrastructure redelivery; database outages reconnect/nack with backoff rather than exhausting business attempts. Historical broker DLQ entries are retained, while current actionable failures are read from PostgreSQL.

Exactly-once external effects require durable recipient idempotency. The local ERP mock ledger is process-local, so no such guarantee is claimed. Real Testcontainers scenarios cover outages, confirms, duplicate delivery, TTL retry, DLQ, reprocessing and broker restart.
