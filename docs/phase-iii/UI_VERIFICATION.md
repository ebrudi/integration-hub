# Phase III UI verification

Verified locally on 2026-11-26 by the real phase3_ui agent. Root owns final API/deployment/Git coordination. No external publication or commits were performed by this agent.

## Final evidence

| Check | Actual result | Local ignored evidence |
|---|---|---|
| Strict Angular AOT/linker/esbuild | Passed, 644523 JavaScript bytes | artifacts/phase3-ui-final-build.log |
| Frontend unit | 15 passed, 0 failed/skipped; 971.658 ms | artifacts/phase3-ui-final-unit.log |
| Installed Chrome E2E | 18 passed, 0 failed/skipped/flaky; 381201.939 ms (6.4 minutes) | artifacts/phase3-ui-final-e2e.log; tests/e2e/results.json; artifacts/phase3-ui-final-results.json |
| Exact browser checkpoint | Started 2026-11-26T16:33:02.794Z; retries configured 0 | Actual final Playwright JSON statistics |
| Workspace audit | 15 authenticated workspaces, EN/TR x light/dark = 60 desktop combinations; 15 mobile views at 390px | Final eighteenth browser case; 237119 ms, including real rate-limit waits |
| Errors and overflow | No page errors or API HTTP errors in the final audit; every document width <= viewport | Final audit assertions; backend rate limits remained enabled |
| Screenshots | 28 actual PNGs total, including 13 new Phase III files | screenshots/; exact new list below |

Commands: project Docker Node 22.22.0 npm test; docker compose build web; docker compose up -d --no-deps --wait web; scripts/E2E.cmd. No global Node/npm, execution policy or Codex settings changed. Final Playwright JSON was copied to ignored artifacts before root's subsequent checks. These are summaries of actual output, not reconstructed raw logs.

The preserved thirteen cases passed in the final eighteen-case run. Five new cases cover six protocol profiles, eight EDI examples/edit/mapping, XML infoset encoding download, schema import/export/validation/versioning, scheduler manual execution/toggle/history, Viewer UI controls, and the full responsive/theme/language audit. Root separately reverified the reported 311-check Phase II baseline before existing UI edits were allowed.

## Delivered source

- Connections preserves two ERP cards and adds configured HTTP/SOAP/FTP/SFTP operations, WSDL inspection, response/fault preview, real file upload/download and safe audit history. FTP has an explicit unencrypted warning. Credentials remain server-managed.
- Workflow retains sixteen node types, actual drag/port connections and immutable execution. Configured adapter selection, EDI input formats, optional immutable schemaId validation and a full-width focus canvas are available.
- EDI uses eight server-provided synthetic examples, editable segment element/component values, validated serialization, structural output and actual bounded mapping preview. Only the first 200 segments are rendered in navigation/syntax presentation; the complete model remains in validation.
- XML provides an ordered namespace-preserving infoset editor and encoded byte download. The UI states that JSON/base64 overhead can exceed the HTTP transport budget.
- Scheduler selects immutable workflows and supports interval/cron/timezone, explicit enable/disable, manual trigger and actual run history. New schedules default disabled.
- Schema registry supports four contract kinds, actual validation/version save/associations, bounded import/export, Unicode definitions and strict imported association shape.
- Queue monitor offers authorized twenty-message batch selection and per-item results. Admin settings expose retention policy preview and explicitly state that no records are deleted.
- Readability/contrast improved; mobile navigation uses scrollable 44px targets. Only navigation scrolls vertically, preserving branding and logout. New navigation no longer duplicates stale child API loads.

## QA findings and fixes

Initial focused runs exposed strict nested-select locator failures, a missing focus button caused by an unmatched Unicode-sensitive replacement, an ambiguous pair of FTP warning matches, and Scheduler mobile overflow (477px versus 390px). Labelled combobox semantics were made explicit and asserted, the actual button was added, the warning assertion targeted its visible localized warning, and the form's label minimum widths/mobile columns were fixed. No global body-overflow hiding was used.

An HTTP-aware audit caught real 429 responses. Duplicate child loads were removed from application navigation. The final audit disables the existing user-facing live-poll toggle, waits one actual API window, and paces navigation at two seconds; it still fails on any API HTTP error. Authentication helpers also observe the unchanged login policy. The bounded audit timeout is 360 seconds, accommodating genuine waits rather than removing assertions.

Visual inspection found full-page captures taken while scrolled displaced fixed sidebars. Capture/navigation now reset document scroll. A few new Turkish labels damaged by PowerShell stdin encoding were corrected using direct UTF-8 patches/ASCII Unicode escapes. Strict compilation caught nullable schema association DTOs and they were corrected to match the actual API. Viewer WSDL/schema actions now disable consistently with server policies.

Only the exact task-owned runner was stopped in the initial known-broken focused attempt to permit root's API handoff. No test was removed, skipped, weakened or reported as passed until the final eighteen-case result.

## Visual scope and limitations

Actual files were opened and inspected for Overview, Message Monitor, Mapping, Workflow focus, Queue/Error Management, EDI, Partners, Connections, Users, Audit, Settings, Scheduler, Schemas, XML and Platform, plus Turkish/mobile representatives. The final browser matrix visits every one of these fifteen workspaces in both themes and languages and all fifteen at mobile width.

Backend diagnostics, status identifiers, profile names and some date formatting retain English. Native file-picker captions follow the installed browser/OS locale. This is not a WCAG certification. Module notices can persist between related administration subsections; broad production UX/volume acceptance remains separate.

Connections are configured local profiles, not arbitrary destination/credential CRUD. EDI editing is structural and synthetic-profile validation, not standards certification. XML infoset fidelity is separate from the legacy mapping projection. Retention is preview-only. Batch UI/retention routes are wired and included in navigation/role audit; their full API state/security semantics are root's smoke evidence, not invented extra browser scenarios.

## New actual captures
- [phase3-connections-en-dark.png](../../screenshots/phase3-connections-en-dark.png)
- [phase3-connections-tr-dark.png](../../screenshots/phase3-connections-tr-dark.png)
- [phase3-connectors.png](../../screenshots/phase3-connectors.png)
- [phase3-edi-editor.png](../../screenshots/phase3-edi-editor.png)
- [phase3-mobile-turkish.png](../../screenshots/phase3-mobile-turkish.png)
- [phase3-scheduler-en-dark.png](../../screenshots/phase3-scheduler-en-dark.png)
- [phase3-scheduler-tr-dark.png](../../screenshots/phase3-scheduler-tr-dark.png)
- [phase3-scheduler.png](../../screenshots/phase3-scheduler.png)
- [phase3-schema-registry-en-dark.png](../../screenshots/phase3-schema-registry-en-dark.png)
- [phase3-schema-registry-tr-dark.png](../../screenshots/phase3-schema-registry-tr-dark.png)
- [phase3-schemas.png](../../screenshots/phase3-schemas.png)
- [phase3-workflow-focus.png](../../screenshots/phase3-workflow-focus.png)
- [phase3-xml-roundtrip.png](../../screenshots/phase3-xml-roundtrip.png)

## Exact final Chrome scenarios

| Scenario | Passed duration (ms) |
|---|---:|
| administrator creates updates and resets an account with actual audit records | 4004 |
| partner editing associations statistics connection tests and preferences use real state | 4076 |
| admin can send XML, repair a failed message and preview/version a mapping | 2966 |
| unauthenticated API calls are rejected | 24 |
| viewer controls respect the authenticated server role | 1343 |
| mapping designer accepts a source-field drag and previews the new connection | 2399 |
| mapping studio previews bounded date arithmetic boolean conditional and concat rules | 3025 |
| array lookup mapping previews versions and round-trips strict JSON definitions with expandable trees | 3358 |
| workflow designer edits a real graph, validates versions and records node results | 45466 |
| queue metrics and structural EDI round trip use live endpoints | 4949 |
| asynchronous message submission polls durable completion and exports filtered metadata | 6852 |
| language and theme preferences persist without persisting authentication | 2658 |
| message payloads are masked by default and raw reveal is explicit and role restricted | 3461 |
| local HTTP SOAP FTP and pinned SFTP connector workspaces execute real operations | 8547 |
| all eight EDI examples parse and serialize with visual editing and actual mapping | 35387 |
| XML infoset preserves namespace prefixes mixed content attributes and Unicode | 3213 |
| schema versions validate import export and schedules invoke the actual workflow engine | 6148 |
| all workspaces fit desktop and mobile in both themes and languages | 237119 |
