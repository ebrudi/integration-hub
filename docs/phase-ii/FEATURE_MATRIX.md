# Phase II feature matrix

Source checkpoint2026-11-26. Actual local acceptance evidence is maintained in [TEST_REPORT](../TEST_REPORT.md). No remote CI, production certification, public push or license grant is claimed.

| Area | Implemented | Explicit limit / deferred |
|---|---|---|
| Workflow |16 node types, visual DAG definition, validation, immutable save/run/history, masked snapshots |32 nodes/64 edges,64000 definition characters,20 seconds/128 steps,4 concurrent runs per API process; no distributed long-running orchestration |
| Routing and processing |Per-token Condition, Router default, Filter, Split/Aggregate, Mapping/Transform, bounded Retry and error edges |100 values per node; retry maximum 3; configured local HTTP only |
| Messaging |Transactional outbox, publisher confirm, durable quorum queues, manual ACK after commit, replay generation/deduplication |At-least-once dispatch; no external exactly-once guarantee |
| Retry/DLQ |10/20-second delay queues,3 attempts, current DB dead letters and broker counts |Historical broker DLQ differs from current database state; BasicGet can report0 consumers |
| Mapping |14 operations including bounded nested array and exact ordinal lookup; preview/immutable versions |Array200 items/depth 4/global 2000 work;2 MB output budget; no arbitrary code/wildcards |
| Mapping UI |Actual nested source/target trees, drag/preview/version, strict JSON import/export; browser roundtrip verified |Schema input is JSON; arrays are selectable leaves with bounded child-rule JSON editing |
| EDI |ORDERS-D96A-synthetic-v1 and 850-004010-synthetic-v1, envelope checks, structural JSON/XML, model serialization |Two profiles only; no general standard/partner certification |
| Identity |Admin user create/list/update/password reset, account activity/security-version JWT validation, Development guards |No SSO, refresh/revocation UI/session registry or self-service password recovery |
| Payload inspection |Viewer metadata only, masked authorized detail, Write raw reveal with audit |Key-based inspection masking is not comprehensive PII detection/DLP |
| Partners |Create/edit/inactivate, validated version/profile associations, real code-linked statistics/history |Associations do not automatically execute workflows; historical codes cannot change |
| Connections |Two configured local profiles, read-only metadata, bounded test |No general connector CRUD/credential vault; no arbitrary URLs |
| Formats |JSON/XML/CSV with existing mapping safeguards |XML namespace URI/prefix fidelity, mixed content and arbitrary empty-array round trip remain limited |
| Further protocols |Deferred |SOAP, FTP/SFTP and additional EDI INVOIC/DESADV/ORDRSP/810/856/997 |
| Operations/release |Local Compose, tests, audit and reproducible scripts |Full production operations, load/availability, remote CI and publication remain separate gates |

Relevant contracts: [API](../API_EXAMPLES.md), [mapping rules](../product/MAPPING_RULES.md), [EDI profiles](../edi/PROFILES.md), [security](../security/PHASE_II_REVIEW.md).


