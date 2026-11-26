# Project status

Updated 2026-11-27. Phase V fixes the real saved-mapping/workflow usability gap while preserving the existing workspace. **Public release remains HOLD** for owner privacy/license/publication decisions and local helper-log cleanup. UI http://localhost:4280; API http://localhost:5180.

## Delivered

Saved mapping versions show name/version/rule count/immutable ID, scroll/focus the editor and provide success/error feedback and copy fallback. Workflow nodes select mapping name/version, supported connections and schemas from catalogs. Structured properties apply immediately; raw invalid drafts cannot silently save/run. Drafts survive node/workspace navigation within the authenticated session; reload/sign-out clears them.

Each real manual/scheduled workflow run now has one durable masked Message Monitor record linked to its execution, actual terminal outcome and node history. Monitoring never queues an extra ERP send. Workflow-origin records reject legacy retry/reprocess; Viewer payload and mutation restrictions remain enforced. Additive migration preserves all existing data and historical executions are not fabricated/backfilled.

Actual owner journey passed using the existing immutable v1/five rules without editing it. All 81 pre-existing mapping fingerprints remain unchanged. Public captures were regenerated on fresh synthetic volumes: 23 Chrome cases pass, including preserved coverage and 180 theme/language/viewport combinations. There are 67 genuine PNGs.

## Runtime and security

The patched seven-service main stack is healthy. State-preserving deployment retained all volume identities, broker hostname/node, 181 messages/81 mapping versions and all 65 ERP receipt payloads. Restart persistence and encrypted pinned SFTP/proxy access passed. Main retention execution remains off; no main erasure occurred.

Trusted official Trivy DB integrity/freshness checks now pass. Initial exact seven-image assessment found 18 Critical/298 High occurrences. Patched deployed manifest/config identities match reviewed scans: zero Critical/High, 67 Medium/28 Low/one Unknown remain. PostgreSQL17.12, Nginx1.30.8, Python3.13.18, RabbitMQ4.2.9 and a Go1.27.4-rebuilt gosu helper are pinned; Alpine package signature and archive hashes are verified. RabbitMQ4.2 support and amd64-only PostgreSQL helper limitations remain explicit.

313 backend unit/23 integration, 19 frontend unit, 23 Chrome and 31/36/46 API cases pass. Final total579=506 regression+49 operations+24 runtime assertions; exact artifacts are maintained in TEST_REPORT, and repeated/focused suites are not double counted. New real source commits include 5199a66 (durable workflow monitoring) and f766273 (mapping/workflow UI/browser proof); final hardening/operations/documentation checkpoints are in git log.

## Remaining gates

No reusable real secret was identified by bounded scans. Development defaults are public synthetic values. One non-noreply Git author and possible owner mapping labels in historical PNGs require owner review. Stopped task-owned backup helper logs may contain a raw broker archive copy; they remain local/untracked, with encrypted authenticated backup available. Deletion requires owner approval and was not attempted.

Apache-2.0 is recommended but not selected. No remote repository, push, public release, history rewrite, global/Codex configuration change, paid service or other-project modification occurred. Original ignored 3.65GB Grype scratch remains untouched. Hosted CI, independent clean-machine installation, full broker restore and production HA/KMS/rotation/offsite DR are not certified.
