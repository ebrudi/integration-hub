# Next steps

Continue only in C:/Projects/integration-hub. Read AGENTS, PROJECT_STATUS, TEST_REPORT, RELEASE_READINESS, SECURITY_AUDIT and phase-iv reports. Preserve main PostgreSQL/RabbitMQ/protocol key/secret/trust/data volumes and actual history.

## Verified handoff

Local scope:495 regression cases + 49 operational checks= 544 passed, seven healthy services,60 actual PNGs. Final 21 Chrome has zero failures/skips/flaky. Main restart retained 152 messages/66 mapping versions and encrypted pinned SFTP access. A-F outcomes and 180 new combinations are documented. No main retention batch was executed.

## Open priorities

1. Obtain a complete trusted current advisory archive (or independently trusted exact raw DB digest), validate checksum/age, then scan the exact seven running images and assess actual findings. The existing SQLite passes quick_check and metadata age only; never fabricate import metadata or bypass TLS/hash/freshness. Three Trivy mirrors and one bounded Grype archive attempt failed.
2. Review final contents/history and author privacy. Owner chooses MIT/Apache source license and author disclosure/privacy plan, then explicitly authorizes repository/visibility/push/release. No automatic history rewrite or global identity change.
3. Observe hosted CI only after an authorized push. Current exact action SHAs and local checks do not imply a remote run.
4. Implement/rehearse production owner lifecycle, KMS/rotation, public TLS renewal/trusted proxies and coordinated full protocol/broker/recipient/offsite recovery. Current examples are bounded local evidence, not RPO/RTO or HA guarantees.
5. Extend generic connectors, binary/stateful file lifecycle, broader EDI/schema/cron/dynamic localization, representative capacity and independent clean-machine/accessibility evidence.

## Reproduction

Start.cmd/Test.cmd/E2E.cmd/Status.cmd/Stop.cmd preserve policy and use pinned Docker Node 22. Finish npm installation/build before browser; serialize auth-heavy/runtime suites. Persistence restarts main services and requires an exclusive browser/mutation window.

Operational scripts: backup-restore-check.mjs; Node tests under tests/backup; tls-check.mjs; clean-install-check.mjs; nginx-dns-check.mjs; production-config-check.mjs. Docs: docs-check.mjs. Publication: security-publication.py. Python feed refresh: security-python-advisories.py. NuGet/npm feed checks are separate; refresh all feeds before release when evidence ages.

Positive retention and restore tests use isolated synthetic targets only. Default main retention execution remains off. Do not erase main data, prune persistent fixtures or delete the ignored3.65 GB Grype scratch without applicable owner approval. Prior cleanup rejection was not bypassed. The stopped unique clean-install projects/configs/volumes and small failed-download artifacts remain for review; see phase-iv/DISK_REVIEW.md.
