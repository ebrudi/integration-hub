# Phase IV independent UI audit

Status: **PASS for the verified local UI scope**, 2026-11-26. Final strict frontend build, 17 frontend units, 21 Chrome E2E cases and five isolated Nginx DNS checks passed. No skipped/flaky browser cases. Production/public-release approval is a separate root-owned gate.

## Ownership and independence

The real `phase4_ui` child agent reviews the Phase II/III frontend written by previous agents. Owned paths: `src/integration-hub-web`, `tests/e2e`, `screenshots`, this report and `DEMO_VISUAL.md`. Root coordinates API contracts and deployment, shared reports and Git. The root's unchanged baseline browser regression passed all 18 cases before new cases were installed.

## Initial source findings

| Area | Finding | Verification state |
| --- | --- | --- |
| Workflow | Focusable nodes allow selection but do not support keyboard positioning. SVG connections have no keyboard removal alternative. | Fixed; keyboard movement/removal/undo verified |
| Workflow | Mutating graph/name/configuration/version controls remain available during save/run. An in-flight save can attach its saved ID to a subsequently edited graph. | Fixed; pending-request mutation freeze verified |
| Workflow | Viewer ports appear enabled although handlers silently return; Start input and End output afford invalid connections. Backend validation remains required. | Fixed; endpoint and Viewer disabled states verified |
| Mapping | Loading another version or editing rules leaves the old preview visible. | Fixed; actual preview cleared after target edit |
| Mapping | Local rule controls do not consistently reflect role/busy state; backend enforcement remains in place. | Fixed; Viewer field/add-rule restrictions verified |
| Navigation | SPA workspace changes have no explicit focus destination; loading bar has no progress role. | Fixed; heading focus and real loading state verified |

## Executed evidence scope

- Preserve and rerun all 18 existing Chrome cases before/after changes.
- Add meaningful keyboard, busy-state race, validation, loading and empty-state coverage.
- Inspect all 15 workspaces in English/Turkish, light/dark, desktop/tablet/mobile; record horizontal overflow and actual API/page errors without weakening server limits.
- Capture real screenshots, inspect representative designer screenshots, and distinguish representative visuals from six independently executed integration demos.

## Implemented remediation

- Workflow nodes support arrow-key movement (Shift moves ten units), bounded in world coordinates. Canvas arrows pan and Home fits. Native port buttons connect nodes; an explicit connection list permits keyboard removal with undo. Start input/End output and Viewer mutation controls are disabled.
- Workflow mutation controls and handlers freeze during save/run/validation. Saved-version changes are blocked while requests are pending. Version history is bounded in a keyboard-scrollable region rather than stretching the execution panel into a large empty column.
- Mapping fields respect role/busy state. Editing rules/test input or loading a version clears stale preview output. Export validation exceptions become visible alerts.
- Navigation has a skip link and heading focus destination; loading is an indeterminate progressbar. Focus indicators and reduced-motion preferences are explicit.
- Admin retention supports actual capabilities, a bounded explicit dry-run and exact candidate table. Applying a fresh plan requires the typed server confirmation and enabled capability. Main environment erasure remains disabled; browser tests must not execute erasure against existing data.

## Final results

Angular strict AOT production build: PASS, 655046 JavaScript bytes. Frontend units: **17 passed, 0 failed, 0 skipped**, including two new boundary/native-key tests. The initial PowerShell wrapper reported npm's update notice stderr as a native command error; a separate native-exit capture confirmed `NATIVE_EXIT=0` for the 17-case unit command. No tooling was updated.

Commands: pinned `node:22.22.0-alpine` with `npm run build && npm test`; separate `npm test` confirmation; `docker compose build web`. Evidence remains ignored under `artifacts/phase4-ui-build-unit.log`, `phase4-ui-unit-confirm.log`, `phase4-web-image-build.log`.

Focused new browser cases: **2 passed**, native exit 0. The first full 21-case run had **20 passed / 1 failed**: the new matrix found actual English/light/mobile Partners width 391px at a 390px viewport. Geometry traced this to intrinsic minimum widths of partner association labels/selects. A local `min-width:0` / `max-width:100%` fix produced actual width **390/390**; no global overflow hiding or tolerance was introduced. Root also fixed the independently observed unordered message-history projection; the latest D capture ends Successful in chronological order.

The final full Chrome run passed **21/21**, **0 unexpected, 0 skipped, 0 flaky**, native exit 0, **758927.823 ms** total (12.65 minutes). It preserves all 18 original cases and adds three meaningful cases. The 180 combinations belong to one E2E case; they are not counted as 180 additional test cases. Authentication and API waits observe the real unchanged server limits; no response errors are ignored and no business API data is fabricated.

| New Chrome case | Actual duration | Result |
| --- | ---: | --- |
| 15 workspaces × desktop/tablet/mobile × English/Turkish × light/dark | 389211 ms | PASS, all 180 combinations; no page/API failures or document overflow |
| Workflow keyboard movement, undo, semantic edge removal, pending-request freeze, Viewer restrictions | 4727 ms | PASS |
| Actual 401 login error, required form state, held real dashboard response/loading, empty search, invalid JSON, preview invalidation, retention dry-run/default-disabled erasure | 5428 ms | PASS |

Runner: the existing pinned Playwright 1.58.2 with installed Google Chrome, one worker and no retries; process-local `NODE_PATH` / `CHROME_PATH` match `scripts/E2E.cmd`. Final evidence: ignored `artifacts/phase4-ui-release-e2e.log` and `tests/e2e/results.json`. An initial direct runner invocation omitted `NODE_PATH` and failed module discovery before tests; correcting its process environment required no dependency or global change. A synchronous keyboard DOM snapshot was replaced by an eventual CSS assertion with the same exact 320px expectation, allowing Angular's actual render to complete.

Browser verification also caught an actual 502 after API container recreation. Nginx had cached its startup address. The fixed internal upstream now uses Docker DNS with a five-second cache and bounded resolver timeout. **Five isolated DNS recovery checks passed**, native exit 0: first backend responds, its old IP is occupied by a parking container, replacement gets a different IP with the same alias, and the unrestarted current web image returns the replacement response. The exact labelled containers/network were removed; no host ports or volumes were used. Entry point: `node scripts/nginx-dns-check.mjs`.

The real child agent opened and visually inspected all 15 new desktop PNGs, Turkish/dark tablet Mapping and Workflow, focused native-size Workflow canvas, keyboard connection list, retention, and A–F outcome panels. All captures come from the actual browser. A–F displays persisted outcomes already verified by the real Phase IV API smoke suites; it does not independently recreate every timer/broker/protocol event.

Screenshot filesystem count is **60 actual PNGs**, including **32 new Phase IV captures**. The final mobile Turkish/dark capture was also opened and inspected. The retention capture shows the exact empty candidate table and disabled confirmation/erase controls. Positive erasure through the browser is **NOT TESTED**: execution remains disabled in the preserved main environment; positive server erasure tests use isolated synthetic databases.

## Screenshot references

- Desktop workspace files: `screenshots/phase4-{overview,message-monitor,mapping-studio,workflow-designer,edi-inspector,partners,connections,scheduler,schema-registry,xml-roundtrip,queue-monitor,audit-trail,users,settings,platform}.png`.
- [Mapping detail](../../screenshots/phase4-mapping-designer-detail.png), [native-size workflow focus](../../screenshots/phase4-workflow-focus.png), [keyboard connections](../../screenshots/phase4-workflow-keyboard.png).
- [Mapping, Turkish/dark tablet](../../screenshots/phase4-mapping-studio-tablet-tr-dark.png), [Workflow, Turkish/dark tablet](../../screenshots/phase4-workflow-designer-tablet-tr-dark.png), [Turkish/dark mobile](../../screenshots/phase4-mobile-tr-dark.png).
- [Actual login error](../../screenshots/phase4-login-error.png), [dashboard loading](../../screenshots/phase4-dashboard-loading.png), [empty message results](../../screenshots/phase4-message-empty.png), [mapping validation](../../screenshots/phase4-mapping-validation.png), [retention dry-run](../../screenshots/phase4-retention-dry-run.png).
- [A–F outcome evidence](DEMO_VISUAL.md).

## Handoff

Owned production/test/script files are frozen. Root owns final Git operations, shared reports and public-release decisions. No child-agent commit, push, repository creation, licence selection or further main-environment HTTP request is performed. Changed frontend paths: `src/{main.ts,app.html,styles.css,workflow.ts,workflow.html,workflow-accessibility.ts,retention.ts}`, `nginx.conf`, `tests/workflow-accessibility.test.mjs`; new `tests/e2e/phase4-{audit,keyboard,states}.spec.ts`; root-granted `scripts/nginx-dns-check.mjs`; this report, `DEMO_VISUAL.md` and the real screenshots. No dependency/lockfile change was needed. `git diff --check` passed for owned paths; raw traces and artifacts were confirmed ignored.

Scope limits: the matrix checks widths, nonempty headings and actual page/API failures across 180 combinations; it does not prove every interactive control in every combination. Representative keyboard, loading, validation, error, empty-state and Viewer restrictions have separate meaningful browser coverage. Some diagnostic identifiers remain English and native file-picker labels follow the OS locale. API-authored workflow graphs must supply meaningful `x`/`y` coordinates; omitted coordinates are genuinely zero and overlap on load. No automatic layout is claimed. Desktop focus/zoom is recommended for designer work. No accessibility certification or exhaustive translation review is claimed.
