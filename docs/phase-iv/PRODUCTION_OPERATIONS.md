# Production configuration and disaster-recovery rehearsal

This is a local, free operational starting point. No paid KMS, public deployment or production infrastructure was created. PASS applies only to the explicit local checks; the project must not be labelled production-ready from these examples.

## Environment and secrets

Keep Development and Production configurations separate. The existing production override requires private signing/database/broker values and disables demo seeding. Validate it with `docker compose ... config --quiet` using process-only values; do not print resolved secret-bearing configuration. Changing an environment password does not rotate an existing PostgreSQL role, stored application password hash or encrypted credential set. Use a separate deployment/project and reviewed migration of retained state.

Provision a non-demo administrator through a controlled path. Existing development demo identities remain blocked in Production; do not assume that every retained non-demo synthetic QA account is a production identity. Inventory/revoke unwanted accounts and rotate independent signing/credential keys before exposure. Password/role/activity changes revoke subsequent application JWT validation; client logout alone is not server-side revocation.

Local protocol credentials use authenticated encryption and a separate protected key volume. This separation is not KMS/HSM availability, rotation, audit or compromise resistance. A provider abstraction must keep key identification/retrieval separate from envelope processing and fail closed when the provider is unavailable. Cloud providers are deferred; no external service activation is implied. Preserve encrypted files, key identity, pinned host trust and private host state as one recovery set, using separately controlled encrypted backups.

## TLS example

`deploy/tls/nginx.conf` is a nonroot TLS termination example on port8443, with TLS1.2/TLS1.3, disabled session tickets and read-only certificate/key paths. Its health route supports the local fixture. The commented upstream stanza shows how to attach to the application network; it is deliberately not an automatically published service or replacement for the running web proxy.

`node scripts/tls-check.mjs` generates a two-day localhost ECDSA test certificate at runtime using the existing protocol-mock cryptography installation. No private key is checked in or globally trusted. It starts an isolated nonroot/read-only/cap-drop Nginx container with a random loopback port and validates certificate trust and hostname using Node's normal verification. It never uses `-k`, `NODE_TLS_REJECT_UNAUTHORIZED=0` or a permissive callback.

Actual local checks: Nginx configuration validation, trusted request, rejection without trust, TLS1.2 and TLS1.3 all passed (five checks). Evidence: `artifacts/phase4-tls-check.log`. Generated private test keys remain only in ignored `artifacts/tls`; never publish them. Production needs an owned hostname, a privately issued/renewed certificate, restricted file ACLs, expiry monitoring and a reviewed trust/revocation process. Enable HSTS only after correct HTTPS is established for the intended hostname. Configure forwarded headers only for explicitly trusted proxies; do not trust arbitrary client-supplied address/scheme headers. These examples do not certify end-to-end application HTTPS or public Internet hardening.

## Forward database migrations

The API currently applies additive Hub, Workflow and Operations migrations during startup, each with a separate history table. Existing frozen migration builders must never be edited to change previously deployed schema. Add a new migration, test upgrade/coexistence on an isolated copy and take an authenticated backup first.

For a controlled production rollout: pause ingestion/schedules, drain or preserve durable broker/outbox state, obtain the coordinated backup set, test restore on an empty isolated target, run a single migration owner, validate histories/constraints/health/authentication, then roll compatible API/worker instances. Do not concurrently run mixed incompatible models or use automatic destructive down-migrations as rollback. If application rollback is not schema-compatible, stop and restore an approved new deployment from the verified backup rather than overwriting the live retained database blindly.

## Graceful shutdown and recovery

API/worker have a35-second Compose stop grace. Workflow execution is bounded20seconds with a5-second persistence budget; scheduler claims have a90-second lease and fenced completion. Cancellation must stop new work, retain durable message/outbox state, leave broker deliveries unacknowledged until committed, and preserve interrupted-run evidence. A forced process kill is a different test from graceful shutdown; no production failover guarantee is inferred from normal container restart.

### Incident runbook

1. Limit exposure and stop new writers without deleting evidence or volumes. Record exact image revisions, configuration references and incident timestamps; do not copy secrets into tickets/logs.
2. Classify failure across database, broker, protocol state, key custody and external recipient. Do not retry blindly if an external side effect may already have committed.
3. Verify encrypted backup checksums and authenticated tags before any restore. Confirm separate access to signing/secret keys and pinned host identity.
4. Provision empty isolated recovery database/state volumes. Restore the logical database with the scoped tool; recover coordinated protocol state through a separately reviewed operation. Never use main/foreign/nonempty targets.
5. Validate all three migration histories, expected record IDs/counts/FKs, non-demo account authentication, current keys, schema/workflow references and local health. Reconcile outbox/generation state and recipient idempotency before resuming sends.
6. Run synthetic A–F workflows against isolated mocks. Observe pending/retry/DLQ/current versus historical broker counts, audit records and scheduler leases.
7. Resume traffic only after explicit deployment approval. Keep original evidence/volumes until retention and rollback decisions are approved.

## Recovery evidence and open gates

`scripts/Backup-Restore-Check.cmd` performs real synthetic database recovery with migration/constraint checks; see [backup details](BACKUP_RESTORE.md). No main database was restored or cleaned. Full protocol-state extraction, broker reconstruction, external ERP ledger recovery, offsite restore, sustained load and measured production RPO/RTO are NOT TESTED. The current synthetic mock's receipt ledger is not durable.

Root's RELEASE_READINESS/SECURITY_AUDIT are authoritative for overall status. TLS example checks and local backup verification do not clear OS image vulnerabilities, remote CI, license choice, public-repository approval or deployment gates.

## Fail-closed configuration verification

`node scripts/production-config-check.mjs` passed two configuration-only checks: missing private production values are rejected, and fresh process-only random values validate with Compose config --quiet. No service is started, resolved secrets printed or secret file persisted. Evidence: artifacts/phase4-production-config.log. This does not provision an administrator, rotate existing database roles or establish a real production deployment.
