# Phase II UI verification

Verified 2026-11-26 against the actual local hardened Compose stack and installed Chrome. Frontend source checkpoint: `f44c26f`. No checks were rerun to prepare this report.

## Final results and evidence

| Check | Actual result | Evidence |
|---|---|---|
| `scripts\E2E.cmd` | 13 passed; 0 failed, skipped or flaky; 89.679 seconds | Existing local ignored `tests/e2e/results.json`, start `2026-11-26T14:08:49.143Z` |
| Frontend unit tests, pinned Docker Node 22 | 11 passed; 0 failed/skipped; 327.903 ms total | Actual tool output summarized below; no separate raw unit log was persisted |
| `docker compose build web` | Strict Angular AOT/linker/esbuild succeeded; **573,277 JavaScript bytes** | Actual tool output; no separate raw log from this agent's build was persisted |
| Running web hardening | UID/GID 101 (`nginx`), read-only root filesystem, `CapDrop=[ALL]`, `no-new-privileges:true` | Actual `docker compose exec -T web id` and `docker inspect` output; local ignored `artifacts/phase2-hardened-deploy.log` |

The unit command was `docker run --rm -v <workspace>/src/integration-hub-web:/app:ro -w /app node:22.22.0-alpine npm test`. The final image uses the existing pinned nginx image, listens on 8080, and puts its PID and temporary files under `/tmp`.

The old `artifacts/final-e2e-script.log` records the earlier five-test suite and is **not** evidence of the final thirteen-test run. This document is a factual summary of executed tool output, not a reconstructed raw transcript. JSON reports and raw artifacts remain ignored.

## Final Chrome scenarios

Durations below are read from the existing final Playwright JSON report. The shared login helper waited for the real authentication rate-limit window; the server limiter was not disabled or relaxed.

| Scenario | Passed duration |
|---|---:|
| administrator creates updates and resets an account with actual audit records | 5,359 ms |
| partner editing associations statistics connection tests and preferences use real state | 6,899 ms |
| admin can send XML, repair a failed message and preview/version a mapping | 6,518 ms |
| unauthenticated API calls are rejected | 46 ms |
| viewer controls respect the authenticated server role | 2,338 ms |
| mapping designer accepts a source-field drag and previews the new connection | 2,870 ms |
| mapping studio previews bounded date arithmetic boolean conditional and concat rules | 4,209 ms |
| array lookup mapping previews versions and round-trips strict JSON definitions with expandable trees | 4,933 ms |
| workflow designer edits a real graph, validates versions and records node results | 33,240 ms |
| queue metrics and structural EDI round trip use live endpoints | 4,070 ms |
| asynchronous message submission polls durable completion and exports filtered metadata | 6,565 ms |
| language and theme preferences persist without persisting authentication | 2,126 ms |
| message payloads are masked by default and raw reveal is explicit and role restricted | 4,011 ms |

The workflow case checks actual palette drag/drop, graph connections, undo/redo, configuration rejection, validation, immutable save, a four-node `Completed` execution with real local ERP Send, per-node results and a 390-pixel overflow assertion. The EDI case parses and serializes both declared synthetic profiles. User tests generate runtime random passwords and deactivate the created account in `finally`, preserving its audit records. Malformed XML repair explicitly reveals the raw payload through the audited authorized endpoint before editing.

## Eleven frontend unit cases

All passed in the actual Node 22 run:

1. Metadata CSV preserves quoted multiline text and neutralizes spreadsheet formulas after whitespace.
2. Schema tree groups actual dot paths and collapse preserves sibling branches.
3. Schema presentation bounds paths and nesting independently of payload contents.
4. Mapping definitions round-trip nested array and lookup configuration without payload data.
5. Mapping import rejects duplicate escaped keys, unknown properties, unsafe targets and malformed operation configuration.
6. Mapping imports enforce shape, size and collection limits.
7. Discovers nested fields while preserving null and arrays as leaves.
8. Rejects ambiguous names and excessive recursion.
9. Classifies processing and dead-letter statuses for operational visibility.
10. Source labels preserve a decimal-looking string and identify native JSON types.
11. Source labels return unknown for invalid, missing, unsafe or oversized input.

## Visual inspection

Actual PNGs were opened and inspected for all twelve screens, including the mobile workflow and Turkish/dark preferences. The fifteen files are:

- [Dashboard](../../screenshots/dashboard.png), [message monitor](../../screenshots/message-monitor.png), [mapping studio](../../screenshots/mapping-studio.png), [array/lookup mapping](../../screenshots/mapping-collections.png).
- [Workflow designer](../../screenshots/workflow-designer.png), [mobile workflow](../../screenshots/workflow-mobile.png), [queue monitor](../../screenshots/queue-monitor.png), [EDI inspector](../../screenshots/edi-inspector.png).
- [Partners](../../screenshots/partners.png), [connections](../../screenshots/connections.png), [users](../../screenshots/users.png), [audit trail](../../screenshots/audit-trail.png).
- [Turkish settings](../../screenshots/settings-turkish.png), [Turkish dark login](../../screenshots/login-turkish-dark.png), [platform](../../screenshots/platform.png).

The mapping-collections screenshot intentionally includes the rejected duplicate-key import alert alongside the retained valid mapping and successful preview. No synthetic metric or simulated browser result is presented as live evidence.

## Scope limits

Workflow nodes support pointer drag and native palette drag/drop; actual connections are edited by clicking an output port followed by an input port, rather than freehand cable dragging. Mapping input/schema discovery remains JSON, with bounded expandable object branches and arrays as selectable leaves; array child rules use the JSON configuration editor. EDI is structural inspection for the declared synthetic profiles, not full standards conformance. No XML namespace-fidelity claim is made. UI labels, preferences and document title support EN/TR; dynamic server validation messages and audit action codes retain their server-provided text.
