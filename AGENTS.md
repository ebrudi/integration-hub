# IntegrationHub agent working agreement

Work only within C:/Projects/integration-hub. Synthetic data only. Do not modify other projects, Codex installation/settings/session history or global tooling. Do not reboot. Never publish, push, activate external/paid services, delete persistent data or choose a final project license without the owner's required approval.

## Current state

Phase IV audits the preserved Phase III beta and adds default-disabled, explicitly approved content retention, an asynchronous key-provider extension, encrypted backup/isolated restore and local TLS examples. Read docs/RELEASE_READINESS.md and docs/phase-iv for current evidence and blocked scans. Full enterprise/production conformance is not claimed. Seven Compose services include the internal protocol mock. Its encrypted secrets/master key/trust/data volumes must be preserved. Never commit keys, raw test traces or artifacts. Never execute retention against main data as part of tests.

The preserved MVP and local Phase II increment include bounded workflows, actual RabbitMQ/outbox/retry/DLQ, fourteen mapping operations and administration. Phase III expanded EDI to eight synthetic profiles. Read docs/PROJECT_STATUS.md, TEST_REPORT.md, ARCHITECTURE.md, KNOWN_ISSUES.md and NEXT_STEPS.md before continuing. No remote CI/public release is claimed. All seven Compose services run locally; preserve working behavior while adding later phases.

## File ownership for parallel work

- Root: solution wiring, Compose/CI/scripts/ADRs, release coordination and final integration verification.
- Backend work package: src/IntegrationHub.* and tests/IntegrationHub.*; domain/application/database/API/worker/security implementation.
- Frontend work package: src/integration-hub-web and tests/e2e; UI/UX, browser checks and screenshots.
- Product/security/writing work package: samples, docs/product, docs/security, README.md/README.tr.md, API/rule references and third-party notice review.

These are ownership boundaries, not claims that agents are still running. Assign named agents/path ownership before new parallel work. Share API contracts early. Do not edit another owner's active files; narrow root grants must be explicit. Final shared docs/Git operations belong to root. Never report simulated agents or unexecuted checks as real.

Phase II used three actual child agents: phase2_messaging, phase2_ui and phase2_edi_security. Their source is frozen; root owns final integration/reporting. See docs/AGENT_REPORTS.md and docs/phase-ii/OWNERSHIP.md for exact assignments and handoffs. Reassign ownership before resuming parallel edits.

Phase III used phase3_protocols (adapters/mock/dependencies), phase3_edi_xml (EDI/XML plus independent security review/docs), phase3_ui (web/browser/screenshots) and root (operations/schema/workflow/Compose/performance/integration). See docs/phase-iii/OWNERSHIP.md. Preserve existing fourteen mapping operations and sixteen workflow types; protocol operations extend HttpRequest configuration rather than inventing incompatible type IDs.

## Build and verification

Use scripts/Start.cmd, Test.cmd and E2E.cmd on this Windows environment. Docker may be absent from PATH; launchers resolve it only for their own process. Existing PowerShell execution policy blocks .ps1 scripts: do not change or bypass the policy. Host Node20 is below Angular's build minimum; use pinned Docker Node22. Portable Node smoke/Playwright commands are supported on the host.

Keep direct dependency versions and lockfiles pinned. Use UTF-8 explicitly when writing text from Windows PowerShell5. Preserve BOM-bearing synthetic fixtures; the engine intentionally handles one initial marker. Keep raw generated logs/artifacts ignored. Run checks appropriate to changed behavior, record actual results and unresolved issues, and update the continuation reports. Do not disable security checks to make a build pass.

## Release boundary

Project license remains pending owner decision; THIRD_PARTY_NOTICES preserves dependency obligations without licensing IntegrationHub source. A local commit is permitted; public repository creation/push/release needs explicit approval. Review RELEASE_PREPARATION.md and the release checklist before any external write.
