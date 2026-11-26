# IntegrationHub 0.1.0 — local MVP release draft

This draft describes verified local behavior. It has not been published or tagged.

IntegrationHub provides a local B2B integration workspace: JWT roles, PostgreSQL message history, real dashboard aggregates, bounded XML/JSON/CSV transformations, a visual mapping designer with twelve declarative operations, versioned definitions, controlled retry and a separate recovery worker. A synthetic ERP mock enables a complete delivery scenario without external business systems.

Actual local checks are recorded in docs/TEST_REPORT.md. Windows Start.cmd/Test.cmd/E2E.cmd and a Docker Compose stack are supplied; real dashboard/mapping screenshots are included. Dependency declarations and third-party notices are preserved.

Known scope: RabbitMQ is provisioned but application broker dispatch/DLQ is pending. Workflow, EDI parser, advanced connectors, complete localization and enterprise user administration remain roadmap work. This release is a portfolio MVP, not production certification.

Publication gates: owner project-license/visibility approval, final source/secret review, repository creation approval and observed CI for the exact pushed commit. No project license has been selected and no public release has been performed.
