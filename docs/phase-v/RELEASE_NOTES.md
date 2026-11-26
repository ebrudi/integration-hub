# v0.1.0-beta release draft - unpublished

IntegrationHub is a local B2B integration workspace with safe visual mapping, bounded executable workflows, durable RabbitMQ messaging, scoped EDI, schemas, scheduling and local protocol mocks.

## Phase V fixes

- Saved mapping versions visibly load with name/version/rule count, automatic editor focus/scroll and a copyable immutable ID with fallback.
- Workflow Mapping selects saved names/versions; connection/schema catalogs reduce manual IDs. Pending node/workspace drafts are retained in the current session and invalid configuration blocks unsafe save/run.
- A real workflow execution now has one durable masked Message Monitor identity, actual terminal outcome and node history. It does not duplicate ERP sends or enter legacy message replay.
- Real browser regression covers the owner's existing five rules and an independent synthetic four-node order-delivery journey; public captures use synthetic isolated data.
- Nginx recovery after API recreation and safe plain-language HTML-proxy error feedback are tested.
- Trusted official advisory data enabled scanning of all seven exact deployed images. Critical/High findings were remediated; remaining findings and support limits are explicit.
- Pinned patched runtime images, signed libxml2 package and rebuilt gosu helper preserve actual upstream notices. Existing broker identity, volumes, mapping versions and ERP receipt contents survive deployment.

## Verification

313 backend unit, 23 PostgreSQL integration, 19 frontend unit and 23 real Chrome tests pass. Final runtime/operational/performance results are maintained in [TEST_REPORT](../TEST_REPORT.md), with earlier failed attempts retained. Remote CI has not run. Local measurements are not production SLOs.

## Before publication

Public release remains HOLD: owner privacy review of author attribution/historical screenshot metadata, final source license and explicit repository/visibility/push/release approval. Local task-helper log confidentiality cleanup also needs owner approval. No public repository or final license exists. See [release gates](../RELEASE_READINESS.md) and [checklist](../GITHUB_PUBLISH_CHECKLIST.md).

Supported EDI/schema/cron/connectors are documented subsets, not certification. RabbitMQ remains on a tested but community-EOL 4.2 patch line; patched PostgreSQL helper is amd64-specific. Unsaved drafts do not survive reload/sign-out, and workflow-origin legacy replay is deliberately unavailable.
