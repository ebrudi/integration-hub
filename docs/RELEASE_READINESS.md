# Release readiness - v0.1.0-beta

Updated 2026-11-27. **HOLD for public release.** Phase V preserves the existing workspace and fixes the actual saved-mapping/workflow journey. Local beta evidence is not production certification.

| Gate | Status | Evidence / boundary |
|---|---|---|
| Phase IV baseline | PASS | 544 historical checks reconciled; seven services, 60 PNGs and 19 commits inspected |
| Protected mapping and data | PASS | Actual existing v1/five rules loaded; all 81 pre-existing mapping fingerprints unchanged |
| Mapping load feedback | PASS | Name/version/rule count/ID, scroll/focus, feedback, copy with manual fallback |
| Workflow selections/drafts | PASS | Mapping name/version resolves immutable ID; connection/schema catalogs; invalid drafts block Save/Validate/Run |
| Real workflow monitoring | PASS | One durable message per execution, actual history/outcome, no duplicate legacy dispatch/replay |
| Backend | PASS | 313 unit + 23 PostgreSQL integration; seven new monitoring/preservation tests |
| Frontend | PASS | Strict Angular AOT, 666701 JS bytes; 19 unit tests |
| Actual-owner browser journey | PASS | Existing five-rule version, four connected nodes, POST local ERP and actual Message Monitor result; no mapping edits |
| Full synthetic Chrome | PASS | 23/23 native exit0; preserved 21 plus two Phase V tests, 180-view matrix |
| Final runtime API/A-F/operations | PASS | 31/36/46 API,49 operations,9 production identity,6 ERP;579 total defined tests/checks |
| Nginx recreation | PASS | Same web reaches replacement API and actual login; split evidence/incomplete attempts disclosed |
| Trusted advisory database | PASS | Official Trivy OCI layer SHA256, extracted DB rehash and freshness; no bypass |
| Initial seven image security | FAIL | 18 Critical / 298 High occurrences, subsequently remediated |
| Exact seven patched main images | PASS | Live platform/config identities match reviewed scans: zero Critical/High; 67 Medium, 28 Low, one Unknown |
| Main patched rollout/persistence | PASS | Seven healthy; same volumes/broker identity, 181 messages/81 mappings and all 65 ERP receipts preserved |
| NuGet/npm/Python feeds | PASS | Zero advisory entries in checked feeds; ten exact Python pins |
| Publication pattern inventory | PASS | Bounded source/history review; final staged refresh required |
| Universal PII/proprietary provenance | NOT TESTED | Pattern checks cannot establish universal absence |
| Historical owner metadata | BLOCKED | Owner-supplied mapping label may occur in historical PNGs; owner review/authorization required |
| Git author privacy | BLOCKED | One non-noreply identity; no history/global identity changes |
| Local backup-helper log cleanup | BLOCKED | Stopped task helper may retain plaintext broker archive in Docker logs; not tracked; deletion requires owner approval |
| License/notices | BLOCKED | Obligations inventoried; final MIT/Apache-2.0 source choice pending |
| Independent clean-machine install | NOT TESTED | Fresh isolated volumes/network reuse local exact image IDs |
| Hosted GitHub Actions | NOT TESTED | Definition only; no remote run or success badge |
| Repository/visibility/push/release | BLOCKED | Explicit owner approval required; no external writes |
| Production HA/KMS/rotation/offsite DR/SLO | NOT TESTED | Bounded local examples only |

Unsaved workflow drafts survive node/workspace navigation in the current authenticated SPA session; reload/sign-out discards them. Workflow-origin records cannot use legacy message replay. Historical executions are not fabricated into new monitored messages.

RabbitMQ remains on its tested 4.2 patch line to preserve persisted state; community support has ended. PostgreSQL's patched helper build is Linux amd64-specific. No full standards certification or zero-CVE claim. Exact test accounting/failures: [TEST_REPORT](TEST_REPORT.md); independent evidence: [QA](phase-v/QA.md), [security](phase-v/SECURITY.md), [UI](phase-v/UI.md).
