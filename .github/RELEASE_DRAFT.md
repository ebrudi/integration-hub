# IntegrationHub v0.1.0-beta — unpublished release preparation

This is a reviewable local release draft. The tag/release has not been created; no repository or public push has been performed. Package assembly versions are not changed by this document.

## Prepared scope

- Preserved .NET10/Angular21/PostgreSQL/RabbitMQ modular platform, four-role JWT enforcement and durable message history.
- Sixteen-type bounded visual DAG workflows, fourteen safe mapping operations, arrays/lookups, schema trees, immutable versions and actual execution history.
- RabbitMQ transactional outbox, confirms/ACK, quorum retry/DLQ, idempotency generations and corrected replay.
- Real local HTTP verbs, SOAP 1.1/1.2/WSDL/Fault handling, FTP and host-pinned password/private-key SFTP, with an isolated protocol mock and AES-GCM runtime credential envelopes.
- Eight explicit synthetic EDI profiles with structural validation/editing/mapping and ordered XML infoset roundtrip.
- Interval/numeric-cron/timezone scheduler, versioned schema subsets, bounded audited batch replay and default-disabled, explicitly approved content retention.
- Bilingual preferences, theme/responsive polish, actual application captures, dependency notices and reproducible local automation.

## Evidence gate

Read [TEST_REPORT](../docs/TEST_REPORT.md), [UI verification](../docs/phase-iii/UI_VERIFICATION.md), [protocol tests/scope](../docs/phase-iii/PROTOCOLS.md) and [security review](../docs/phase-iii/SECURITY_REVIEW.md). Current Phase IV evidence is in [release gates](../docs/RELEASE_READINESS.md). OS image scans and current Python advisories remain blocked. Local backup/isolated restore and TLS examples do not establish production readiness; hosted CI is unobserved.

[Six demo scenarios](../docs/DEMO_WALKTHROUGH.md) document local XML order, EDI, SFTP CSV, error recovery, scheduled workflow and SOAP mapping flows. Each points to actual executable tests; only the final test report determines their observed results.

## Explicit limits

Profiles are fixed to local mocks, not arbitrary external connector/credential CRUD. No binary transfer, FTPS, dynamic imported WSDL/WS-Security, general distributed long-running scheduling, complete JSON Schema/XSD or EDI standard/partner certification is claimed. XML infoset fidelity differs from source lexical/byte spelling and from legacy business mapping. Retention previews never erase content; a separately enabled Admin operation erases bounded approved content while retaining identity/idempotency/audit. The local master-key volume is not an enterprise KMS/HSM. ERP receipts are process-local, so distributed exactly-once effects are not guaranteed.

Production requires private secrets/owners/TLS, rotation and recovery, durable recipient idempotency, backup/retention/monitoring, OS image review and capacity evidence. Public synthetic development defaults remain documented in history; no history rewrite has occurred.

## Owner decisions before external writes

1. Select the final source license after reviewing the proposal and third-party obligations.
2. Approve repository creation for ebrudi/integration-hub, chosen visibility and reviewed contents.
3. Approve pushing the actual local development commits.
4. Observe hosted CI for that exact commit, then approve publishing/tagging v0.1.0-beta.

No license grant, repository creation, push, tag or publication is authorized by this draft.
