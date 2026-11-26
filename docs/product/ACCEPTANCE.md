# Product backlog and acceptance contract

Status at creation: requirements defined; implementation and acceptance are unverified. See ../../docs/TEST_REPORT.md for actual runs. No item becomes complete merely because its UI exists.

| Priority | Work package | Acceptance evidence |
|---|---|---|
| P0 | Reproducible foundation | Clean checkout starts with Docker Compose; health checks pass; documented ports bind only to loopback; data survives service restart. |
| P0 | Authentication and authorization | Development login works; wrong password returns 401; absent token returns 401; Viewer mutation returns 403; token issuer, audience, expiry and signature checked. |
| P0 | Safe transformations | XML order -> JSON; CSV customers -> JSON; JSON products -> XML; malformed input returns controlled error; DTD/XXE rejected; escaping and nested values verified by tests. |
| P0 | Message lifecycle | Submit stores payload, correlation ID, status and history; filters and pagination work; retry is authorized and recorded; repeated idempotency key cannot create duplicate work. |
| P0 | Mapping | User selects source and target fields visually; required/default/constant/type rules preview expected output; save creates immutable version; invalid rule rejected; no dynamic code evaluation. |
| P0 | End-to-end scenario | Submit XML order, transform, deliver to local ERP mock, observe successful persisted message and corresponding mock receipt. |
| P0 | Operational dashboard | Counts and chart buckets derive from persisted messages; submitting success/failure changes relevant counts; no invented production metrics. |
| P1 | Worker, broker and retry | Durable publishing, acknowledgement after durable work, bounded attempts, exponential backoff, DLQ and safe replay tested across restart. |
| P1 | Workflow | Receive/Validate/Transform/Route/Send/Retry/ErrorHandler/End graph saves and versions; invalid edges/cycles rejected; test run records node history. |
| P1 | Partners and connections | Unique partner code, active flag, message capabilities and associations persist; secrets encrypted; target validation prevents arbitrary internal network access. |
| P1 | EDI | Explicitly scoped ORDERS D96A and/or 850 004010 grammar validates envelope and segment counts; malformed envelopes rejected; support matrix published. |
| P2 | Additional protocols | SOAP, FTP and SFTP implemented only with bounded timeouts, credential protection and local fixtures; unsupported protocols visibly labelled. |
| P1 | Portfolio release | Backend/frontend build, unit/integration/E2E results and vulnerability scans recorded; real screenshots; English/Turkish README; owner approves license and publication. |

## Roles

- Admin: users/settings plus operational and definition permissions.
- Integration Developer: mapping/workflow/partner/connection definition changes and test execution.
- Operator: monitor payload/history and authorized retry; no user/definition administration.
- Viewer: read-only dashboard and monitor; payload visibility should be an explicit policy.

Each policy must be checked server-side. UI hiding alone does not satisfy acceptance.

## Release gates

MVP requires every P0 criterion with actual recorded evidence. P1/P2 gaps remain visible in roadmap and known issues. Complete feature descriptions must distinguish shipping behavior from future work. Public push, repository creation and final license selection remain owner decisions.
