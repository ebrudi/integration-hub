# Encrypted backup and isolated restore

The Phase IV tools make PostgreSQL logical backups and verify recovery only into an explicitly labelled, empty, synthetic test target. They do not restore over the running development database or remove application volumes. No production disaster-recovery certification is claimed.

## Commands and custody

Use `scripts/Backup.cmd`, `scripts/Restore.cmd` and `scripts/Backup-Restore-Check.cmd` from the repository. They are Node wrappers and do not change PowerShell execution policy. Docker is resolved only for the child process. The backup passphrase must come from the process environment variable `INTEGRATIONHUB_BACKUP_PASSPHRASE`, 24..1024 characters. Use a high-entropy private value and keep it separately in an owner-controlled password/key store. Never put it in a command argument, checked-in `.env`, manifest, log or screenshot.

For an interactive Windows PowerShell session, enter rather than hardcode the value:

```powershell
$taskBackupSecret = Read-Host 'Backup passphrase' -AsSecureString
$taskBackupPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($taskBackupSecret)
try { $env:INTEGRATIONHUB_BACKUP_PASSPHRASE = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($taskBackupPointer) }
finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($taskBackupPointer) }
try { node scripts/backup.mjs }
finally { Remove-Item Env:INTEGRATIONHUB_BACKUP_PASSPHRASE }
```

The environment value and immutable managed strings remain process-memory exposure, not HSM-backed custody. The script never prints the value. Generated verification backups intentionally use an ephemeral random passphrase; they are synthetic test evidence, not recoverable owner backups after the test exits.

Default source is the current Compose PostgreSQL container. `--container` may identify this stack or an explicitly scoped `integrationhub-phase4-*` fixture, with PostgreSQL service labels. Optional `--protocol-container <same-project-protocol-mock>` captures encrypted credentials, master key, pinned trust, host key and synthetic files into a second encrypted archive. It cannot select a foreign project's container.

Outputs go only into a new directory below ignored `artifacts/backups`. The default uses a UUID; `--output` must stay under that boundary. Existing directories are never overwritten. Symlink/junction paths and symlink/hardlink archive files are rejected. Each captured archive is limited to 256 MiB by this local tool; larger deployments need a reviewed streaming/enterprise backup implementation.

## Format and integrity

`pg_dump` runs in custom format with `--no-owner --no-acl`, using the source container's own matching PostgreSQL client. No password is passed in arguments or printed. A single logical PostgreSQL dump uses PostgreSQL's transactionally consistent snapshot; it does not require application data deletion or a database reset.

Each archive uses AES-256-GCM, a random 16-byte scrypt salt, 12-byte nonce and 16-byte authentication tag. Scrypt parameters are fixed at N32768/r8/p1 with a 64 MiB memory bound. Artifact names are authenticated data. The manifest records SHA256 of encrypted bytes, byte length, nonce/salt/tag, source database/image identifiers and capture time. It contains no passwords, tokens or decrypted customer payloads. AES-GCM provides authentication with the private passphrase; a SHA256 alone would not establish authenticity.

```text
node scripts/restore.mjs --backup artifacts/backups/<id> --verify-only
```

Verification checks manifest format/parameters, regular files, size, SHA256 and GCM authentication for every entry before any restore. Plaintext dump/tar bytes exist only in bounded process memory and are cleared after use. The manifest itself is informational; target database identity comes from inspected target-container metadata, not user-controlled manifest paths.

## Restore boundary

```text
node scripts/restore.mjs --backup artifacts/backups/<id> --target <isolated-container> --confirm-isolated-restore
```

This is intentionally a test/rehearsal restore interface. It requires all of:

- Container/project names scoped to `integrationhub-phase4-*`.
- Labels `integrationhub.restore-target=true`, `integrationhub.synthetic=true`, and PostgreSQL service identity.
- A database with no non-system tables.
- Explicit `--confirm-isolated-restore` and a fully authenticated backup.

It refuses the main `integrationhub` project, foreign/unlabelled targets, nonempty databases and overwrite/`--clean` behavior. It runs `pg_restore --list`, then an error-stopping single-transaction restore. A failed authenticated archive cannot write a target. A source/target identity mistake is checked before mutation. Only trusted IntegrationHub archives should be used; logical dumps can contain executable SQL definitions.

The tool authenticates a protocol-state tar but does **not** automatically extract it into running volumes. Recover ciphertext/master key/trust/private host state together into newly provisioned, empty, isolated volumes through an independently reviewed operation. Validate archive member paths, forbid symlinks, preserve intended UID/GID and mount read-only in the API. Never combine a new master key with old ciphertext or silently regenerate trust after loss. Production KMS implementations must back up key references/custody according to their provider, not export managed key material through this local bundle.

## Consistency and exclusions

Database and protocol captures are separate snapshots. Quiesce scheduled/file writers for a coordinated production capture; this tool does not claim a distributed atomic snapshot across database, filesystem and broker. RabbitMQ quorum state is not a substitute for a logical database backup. Preserve broker volumes for incident analysis and reconcile outbox/unacknowledged deliveries using generation/idempotency semantics. ERP mock receipts are process-local and cannot establish exactly-once effects after an ERP restart.

PostgreSQL cluster roles/passwords, operating-system configuration, TLS private keys and a production signing key are not in the logical dump. Provision them privately. Restore the supported PostgreSQL major version, review extensions/roles and apply only forward compatible application migrations. See [production/DR operations](PRODUCTION_OPERATIONS.md).

## Actual verification

Local ignored evidence: `artifacts/phase4-backup-unit.log`, `artifacts/phase4-backup-restore.log`. Six Node tests passed for crypto roundtrip, checksum tampering, incorrect passphrase/tag, path traversal, explicit restore confirmation and filesystem links. The real container check uses fresh PostgreSQL 17.9 and the current API image, applies all three EF migration histories, creates synthetic records/FKs, captures database and protocol state, authenticates both archives and restores only an empty labelled target. It checks records, relationships, enforced foreign keys, migration/user/partner counts and nonempty-target refusal. Final application restart/authentication evidence is recorded in the same log and root TEST_REPORT.

All verification database/protocol storage uses task-owned tmpfs. Only exact task-created containers/network are removed afterward; no existing application or other-project volumes are deleted. Encrypted test backups and generated TLS artifacts remain ignored. Do not treat a successful local rehearsal as proof of production RPO/RTO, point-in-time recovery, offsite custody or full protocol/broker failover.

Final current-backend-image rerun: **14/14 PASS**, exit zero, **120,429 ms**, API image `sha256:86bee778b96ecfbd48e44b752f59e072a2f1d82d3b2ed098e8b50bab6a5034f5` (created `2026-11-26T17:48:56.379221739Z`). Evidence: `artifacts/phase4-backup-restore-final.log`. This replaces the earlier old-image rehearsal as final backend recovery evidence; unchanged crypto-unit and TLS evidence is separate. The image contains the current retention/key-provider implementation. Main database records and persistent volumes were not restored, erased or deleted.
