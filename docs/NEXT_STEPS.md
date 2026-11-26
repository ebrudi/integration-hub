# Next steps

Updated 2026-11-26. Continue in C:/Projects/integration-hub, main. Read AGENTS, PROJECT_STATUS, TEST_REPORT, KNOWN_ISSUES and phase-iii reports first. Preserve existing data/volumes and actual commit history.

## Verified handoff

Local beta: 304 backend units, 9 real container integration, 15 frontend units, 18 Chrome E2E, 31 original API, 35 Phase II API, 46 Phase III API, 9 production identity and 6 ERP checks =473 passed. Seven services healthy. Restart retained 106 messages/47 mapping versions and operations/history/encrypted SFTP access. Twenty-eight screenshots; 60 desktop and 15 mobile cases. Source/roles: AGENT_REPORTS.

## First next work

1. Resolve Grype public advisory DB unexpected EOF, validate the DB and review all seven image scans. Do not skip TLS/hash/age checks or claim empty result files mean zero findings.
2. Review owner license choice, intended visibility and exact publication contents. No repo/push/tag without explicit authorization; remote CI is not observed.
3. Design production owner provisioning/KMS/rotation/TLS/backups/restore/retention enforcement, broker operations and representative capacity tests.
4. Add general secure connector registry and text/binary file lifecycle, then broader schema/cron/EDI/event scope with acceptance tests.
5. Complete dynamic localization/accessibility and clean-machine human installation evidence.

## Commands

Use project Start.cmd/Test.cmd/E2E.cmd/Status.cmd/Stop.cmd. Test.cmd includes all three API smoke suites; it requires the running seven-service stack. Production isolation: node scripts/production-security-check.mjs. Restart: node scripts/persistence.mjs. Bounded measurements: dotnet run --project tests/IntegrationHub.Benchmarks -c Release; node scripts/phase3-performance.mjs. Avoid concurrent login/API-heavy suites: real server limits remain enabled.

PowerShell policy remains unchanged; do not bypass it. Angular uses Docker Node 22.22.0; host 20.18.0 and global settings are preserved. Source/dependency locks/notices are committed; artifacts, generated secrets and traces stay ignored. The partial public scanner DB remains after automatic cleanup rejection; do not evade that block or delete unrelated/application volumes.
