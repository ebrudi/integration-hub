# IntegrationHub 0.2.0 — local Phase II release draft

This draft describes verified local behavior. It has not been published or tagged.

IntegrationHub extends its local B2B workspace with bounded sixteen-type visual workflows, fourteen safe mapping operations including arrays/lookups, RabbitMQ transactional outbox/confirm/ACK/retry/DLQ, two synthetic EDI structural profiles, partner management and admin user lifecycle/token revocation. A local synthetic ERP enables actual delivery without external business systems.

Actual local checks are recorded in docs/TEST_REPORT.md. Windows Start.cmd/Test.cmd/E2E.cmd and a Docker Compose stack are supplied; real dashboard/mapping screenshots are included. Dependency declarations and third-party notices are preserved.

Known scope: connections are two fixed local HTTP profiles; SOAP/FTP/SFTP, generic credential storage, six additional EDI profiles, namespace-preserving XML roundtrip, event-triggered workflows and full production operations remain deferred. EDI standard certification and distributed exactly-once effects are not claimed. See docs/KNOWN_ISSUES.md.

Publication gates: owner project-license/visibility approval, final source/secret review, repository creation approval and observed CI for the exact pushed commit. No project license has been selected and no public release has been performed.
