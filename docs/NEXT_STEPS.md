# Next steps

Checkpoint 2026-11-26: verified local MVP and twelve-operation mapping increment. All six Compose services are healthy. UI http://localhost:4280; API http://localhost:5180. The current branch is main; no remote is configured, and no public release or project license grant has been made. Development credentials are in README/.env.example. All data is synthetic.

## Continue development

1. Read AGENTS, PROJECT_STATUS, TEST_REPORT, ARCHITECTURE and KNOWN_ISSUES. Preserve the verified MVP before changing message lifecycle contracts.
2. Next major Phase 4 task: durable RabbitMQ outbox/consumer acknowledgement, bounded retry/DLQ and broker-restart recovery. Broker service is provisioned only; current worker polls PostgreSQL, recovers Pending messages and retries failed ERP delivery.
3. Define the API behavior for asynchronous submission before replacing synchronous transform (HTTP status 202, polling and UI states will affect smoke/E2E). Retain stable message ID delivery keys and DB row-lock/idempotency guarantees.
4. Add workflow definition validation/versioning and bounded node execution/history before claiming a functional workflow designer. Then partner edits/associations and secure allowlisted connection management.
5. Phase 5: explicit EDI profiles with conformance tests, SOAP/FTP/SFTP/webhook local mock adapters, full localization and enterprise user/settings lifecycle. Fixtures are not parser support.
6. Improve schema registry/tree/array mapping, SQL dashboard aggregation, retention/load tests and production security operations.
7. Before any public release: owner license/visibility approval, source/secret review, actual remote CI and remaining image/security checks. Use RELEASE_PREPARATION and PORTFOLIO_RELEASE_CHECKLIST; do not push merely because a remote account is available.

## Reproduce current verification

```text
scripts\Start.cmd
scripts\Test.cmd
scripts\E2E.cmd
node scripts/persistence.mjs
node scripts/performance.mjs
```

Start/Test/E2E.cmd were actually exercised. Final component results: 63 backend unit tests, 3 PostgreSQL integration tests, 5 frontend unit tests, 5 Chrome E2E tests, 31 API checks, 6 ERP tests. Restart retained 26 messages and 10 mapping versions. Raw logs/TRX/JSON are ignored local artifacts; actual PNGs and reports are committed.

## Safe environment boundaries

Docker executable may be absent from PATH; project .cmd launchers resolve its standard installation path process-locally. Existing PowerShell policy blocks .ps1: do not change or bypass it. Frontend compiles in Docker Node 22; host Node 20 runs portable smoke/Playwright only. No global install/update, Codex setting/session modification or other-project change is needed. Stop.cmd retains volumes; do not delete persistent data without approval.

All three child agents finished scoped work. Reassign explicit path ownership before parallel work. Domain/Application/Infrastructure/API/Worker and frontend build from source; new dependencies must remain exact-pinned/audited with lockfiles and notices.
