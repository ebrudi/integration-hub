# Phase V mapping and workflow user journey

Status: **PASS for the verified local UI scope**, 2026-11-27. Strict frontend build, 19 unit cases and the final 23-case Chrome suite passed. The owner-specific journey separately passed without changing its mapping. Public screenshots use the isolated synthetic workspace; historical Git privacy and publishing decisions remain root/owner gates.

## Ownership and preservation

The real `phase4_ui` child agent was reassigned by root to the Phase V frontend, new `phase5-user.spec.ts`, Phase V screenshots and this report. Backend, migration and shared progress files remain root-owned. Root subsequently authorized one path-scoped local frontend/tests/screenshots commit, excluding Dockerfiles and other agents' files. The owner's existing mapping is read-only throughout agent work: no edit/delete/version creation under its name. The protected database fingerprint, raw mapping definition and owner-specific screenshots remain ignored artifacts and are not committed here.

## Implemented behavior

- Loading a saved mapping now scrolls and focuses the mapping name, identifies its name/version/rule count in a visible banner and shows its real immutable version ID. Copy has a clear selected-text/Ctrl+C fallback when clipboard permission is unavailable.
- Workflow Mapping nodes search real saved mapping names/versions and bind the selected immutable ID. Validate nodes select actual schema versions; connection profiles remain allowlisted server metadata. JSON configuration remains an explicit advanced path.
- Structured property/selector changes apply to the current draft immediately. Raw JSON is retained per node, including invalid text, across node selection and workspace navigation. Save/Validate apply valid drafts and locate invalid configuration instead of silently losing it.
- Workflow state stays in memory in a lazily mounted component while authenticated. Sign-out or page reload clears it. Loading another saved workflow requires explicit confirmation before replacing an edited draft.
- New monitored run responses expose an explicit Message Monitor action through the additive `messageId` contract. Workflow-origin messages identify their execution and do not offer legacy message retry controls; the backend remains authoritative.
- Shared API feedback replaces proxy HTML/server internals with bounded actionable English/Turkish text, retains safe structured validation details and handles interrupted/network/non-JSON success responses.

## Verification

Final isolated strict AOT build passed (**666701 JavaScript bytes**); **19 frontend unit cases passed**, zero failures/skips, native exit 0. No global package or dependency/lockfile change was made. Native BuildKit was used to avoid changing host `node_modules`/`.aot` while root preserved the baseline. Evidence: ignored `artifacts/phase5-ui-build-final.log` and `phase5-ui-unit-final.log`.

Focused browser coverage: **2/2 passed**, native exit 0, **14.9 seconds**. The actual owner's existing mapping was selected through `PHASE5_EXISTING_MAPPING_NAME`; its original v1/five rules and exact ID/name/version/rules fingerprint remained unchanged. The journey creates its own synthetic workflow/delivery, not a new owner mapping version. CI defaults to a uniquely named synthetic five-rule mapping and never creates a replacement when an existing-name environment override is set.

The real GUI case loads/focuses the five-rule editor, checks its visible ID/copy fallback and 390px width, selects its actual ID in the searchable workflow catalog, preserves invalid raw configuration across node/workspace navigation, reports it at the correct node, removes the unused Transform node and creates exactly **Start → Mapping → Send → End**. It explicitly chooses `local-erp-orders` and POST, validates, saves and runs. All five actual output fields are asserted: orderNumber, uppercase customerName, numeric amount, currencyCode and quantity. The new Message Monitor record is opened through the real response `messageId` and preserves execution identity/output. No protected mapping save/edit/delete occurs.

The first focused run exposed a strict locator ambiguity between global and inline configuration alerts. Scoping to the actual property-panel alert preserved the visible-error criterion; no source, security control or acceptance condition was weakened. Successful focused evidence is ignored `artifacts/phase5-ui-focused-e2e-retry.log`.

The error case injects only a synthetic HTML 502 transport failure, verifies actionable EN/TR rendering and leaves business API data real. Clipboard denial is injected to verify the explicit fallback without changing the machine clipboard. Neither injection is counted as a real backend outage or delivery success.

Root performed deployment/health/migration and then handed over the exclusive HTTP slot. The focused checks above used that approved running instance; the slot was returned for the independent API recreation/browser-login gate before full regression.

Final isolated Chrome suite: **23/23 passed**, **0 unexpected, 0 skipped, 0 flaky**, native exit **0**, **749200.352 ms** (12.49 minutes). This preserves all 21 existing cases and adds two; the separate owner-focused repetition is not counted as additional unique test cases. The suite retained its real authentication/API pacing and all 180 viewport/language/theme combinations. No retries, disabled tests, relaxed security or mocked business success were introduced. Evidence: ignored `artifacts/phase5-ui-release-e2e.log` and `tests/e2e/results.json`.

| New case in the final synthetic suite | Actual duration | Result |
| --- | ---: | --- |
| Saved five-rule mapping → preserved GUI draft → four-node ERP workflow → Message Monitor | 7392 ms | PASS |
| Actionable EN/TR proxy feedback without raw gateway HTML | 1567 ms | PASS |

The fresh workspace's retention execution flag was set **false before the suite**, matching the unchanged existing dry-run/default-disabled browser acceptance criteria. Positive erasure tests remain separate isolated backend evidence. Root owned the patched image selection and four-migration deployment; this child did not change that configuration or the preserved main data.

## Actual screenshots

All six owner-journey captures were opened and visually inspected, then copied to ignored `artifacts/phase5/owner-journey` for privacy review. All six public paths below were overwritten by equivalent actual captures from the isolated synthetic full suite and inspected again. The proxy error image is explicitly the synthetic transport-failure case. Existing historical Git screenshots can still contain the owner's mapping label; no history rewrite or image deletion is authorized, and that remains an owner privacy/release gate.

- [Loaded synthetic mapping](../../screenshots/phase5-loaded-mapping.png), [390px loaded editor/banner](../../screenshots/phase5-loaded-mapping-mobile.png).
- [Actual four-node canvas](../../screenshots/phase5-workflow-canvas.png), [four completed nodes and all five output fields](../../screenshots/phase5-workflow-mapping.png).
- [Actual monitored execution/input/output/timeline](../../screenshots/phase5-monitored-execution.png).
- [Actionable Turkish proxy feedback](../../screenshots/phase5-friendly-proxy-error-tr.png).

## Independent current-image review

The filesystem contains **67 real PNGs**. Modification-time comparison with the final reporter start timestamp confirms **58 were regenerated during the synthetic 23-case suite**. The nine older files were individually opened and reviewed: `phase4-demo-a` through `phase4-demo-f`, `phase4-mapping-designer-detail`, `phase4-workflow-focus` and QA's `phase5-api-recreate-login`.

The eight older manual images show explicit synthetic order/EDI/SFTP/SOAP/recovery outcomes or the default editor; none displays the protected mapping label. QA's login-after-recreation capture is a main-environment synthetic dashboard/QA workflow history, not an isolated-run capture; it also shows no protected mapping label. The regenerated full-page `mapping-studio.png` was inspected through its entire saved-version registry and contains only synthetic mappings. All six final Phase V images were inspected: the long synthetic name wraps correctly at 390px; the four-node canvas is aligned/readable; all five actual output fields and monitor history are visible; the Turkish proxy alert contains no raw HTML/upstream address. No image was fabricated or retouched.

This current-tree review does not erase or clear the historical Git screenshot/author privacy gate. The owner-specific evidence remains private under ignored artifacts. Root owns the final publication/privacy assessment.

Clipboard's denied-permission fallback is tested; normal system-clipboard write is not exercised by automation. Drafts are session memory, not durable autosave; explicit logout/reload clears them. Backend failure details/status identifiers remain partly English. No general production/accessibility claim follows from these bounded checks.

## Isolated runner URL audit

All 23 browser cases use relative navigation/API requests. `BASE_URL` in `playwright.config.ts` selects the isolated web origin (fallback is local port 4280); the same base is inherited by `page.request`. The shared sign-in helper honors `DEMO_PASSWORD`. `API_URL` is not read by the browser suite and must be configured separately for Node smoke scripts. No test hardcodes main port 5180. `PHASE5_EXISTING_MAPPING_NAME` must be unset for synthetic public captures. Existing test files/configuration/auth helper were not weakened or modified.

The final launch read credentials directly from the ignored workspace context into process environment without printing them, set the isolated `BASE_URL`, removed the owner-name override and refused the main UI port. All browser contexts have closed, and the isolated HTTP slot has been returned to root. Source and tests remain frozen; no push, public repository, history rewrite or final license choice was performed by the UI child.
