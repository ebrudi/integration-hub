# Independent operations review

Reviewer: actual `phase4_operations` child agent. Application sources were reviewed read-only; root owns fixes and final regression evidence. No standard-conformance or production-readiness claim is made.

## Findings delivered to root

- **Cron wildcard-step day semantics:** `ScheduleClock.Next` treated `*/1` as a restricted day-of-month expression when combining day-of-week. `0 0 */1 * 1` could run daily instead of Mondays. Root acknowledged and owns correction and regression tests.
- **CSV schema header-only validation:** required columns were checked only while iterating parsed data rows. A header-only payload with incorrect headers could pass. Root acknowledged and owns header-level validation and regression tests.
- **CSV schema duplicate property ambiguity:** duplicate schema/column JSON properties can use last-property wins semantics. Consistent strict duplicate rejection is recommended; final disposition belongs in the release report.
- **Database-only disaster recovery:** confirmed-published outbox rows are not automatically republished after losing RabbitMQ state. Logical PostgreSQL recovery is proven; coordinated broker recovery and recipient-ledger reconciliation are separate gates. Do not claim exactly-once delivery or recoverability from database backup alone.

## Protocol fixture build compatibility

Baseline integration harness failed while Testcontainers' image builder created the protocol fixture. Root independently reproduced a successful Docker CLI build from the same Dockerfile. Under an explicit narrow grant, this reviewer replaced only image construction in `ProtocolIntegrationTests.cs` with a bounded, real CLI build: unique image tag, argument-list execution without a shell, concurrent captured output and complete failure diagnostics. Existing HTTP, SOAP, FTP, password/key SFTP, wrong-pin and wrong-key assertions remain intact. No prebuilt-image fallback is used. The unique image remains locally available for inspection; no shared image pruning is performed. Root owns the final .NET test execution.

## Evidence owned by this work package

- Six Node backup security/unit tests passed.
- Fourteen real isolated database/protocol-backup/restore checks passed; source and target were task-owned synthetic containers with tmpfs database storage.
- Five Nginx TLS checks passed with explicit local certificate trust and hostname verification. Untrusted certificate rejection was tested.
- See `BACKUP_RESTORE.md` and `PRODUCTION_OPERATIONS.md` for boundaries. Raw logs, encrypted fixture backups and runtime test certificates remain ignored under `artifacts`; private keys are not publication assets.

All findings require root's consolidated status; these counts are work-package checks, not additional independent copies of final regression checks.
