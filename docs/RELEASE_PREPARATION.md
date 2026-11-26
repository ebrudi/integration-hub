# Release preparation

Target ebrudi/integration-hub, proposed v0.1.0-beta. Unpublished; no remote, push, release tag or final source license created. Overall status: **HOLD**, see [current gates](RELEASE_READINESS.md).

## Actual stages

Original 14 commits remain intact. Phase IV source commit7da4bcc adds retention/key-provider/cron/CSV fixes with 313 unit/16 integration proof. Commitda3619d adds encrypted recovery/TLS/isolated install and lighter ERP probe. Commit9f80f00 orders timelines/verifies proxy restart, and9cbc6a9 contains the verified UI/browser/screenshots. The final documentation stage is in actual git log; no future hash is invented.

The original 473 suite members were rerun, with a corrected real protocol test image-build adapter. Current exact results, earlier failures and new checks belong to [TEST_REPORT](TEST_REPORT.md). Local tests do not establish hosted CI or production readiness.

## Reviewable publication package

English/Turkish READMEs, actual PNGs, architecture/ADRs/Mermaid, A-F demo guide, API examples, troubleshooting/security/contribution/changelog, dependency notices and a read-only GitHub Actions definition are present. New encrypted backup/restore/TLS/clean-install scripts are local/isolated, not paid services. Generated keys/config/backups/logs/traces/scanner DBs stay ignored.

[MIT/Apache comparison](phase-iv/LICENSE_REVIEW.md) recommends Apache-2.0 for its explicit patent terms, subject to owner choice. Third-party obligations including mock dependencies remain independent. No final LICENSE was added.

Repository description: B2B integration workspace with .NET10, Angular, bounded visual workflows, safe mapping, RabbitMQ outbox and scoped EDI inspection.

Topics: b2b-integration, dotnet, angular, postgresql, rabbitmq, data-mapping, middleware, docker-compose, clean-architecture.

## Gates before external writes

OS image scans are BLOCKED; no vulnerability clearance is claimed. One non-noreply Git author identity requires owner privacy review. Hosted CI is unobserved; no passing badge. Owner must approve final license, repository/visibility/contents, push and public release separately. Never rewrite history or change global Git identity automatically.

Use [GITHUB_PUBLISH_CHECKLIST](GITHUB_PUBLISH_CHECKLIST.md) before requesting concrete final approval. No executable publication commands are needed while blockers remain.
