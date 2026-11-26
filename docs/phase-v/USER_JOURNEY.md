# Saved mapping to a real monitored workflow

Use the Development sandbox only. Preserve existing definitions; save a separately named workflow for testing. The actual owner's immutable v1/five-rule mapping was verified without editing or creating another owner version. Public screenshots use a separate synthetic five-rule mapping instead.

1. Sign in as Admin or Integration Developer. In Mapping Studio, choose a saved version and click Load. The loaded banner reports name, version, five rules and immutable ID; the editor scrolls into view and receives focus. Copy ID uses the clipboard, with a selectable manual fallback if browser permission is unavailable.
2. Open Workflow Designer. Arrange Start, Mapping, Send and End, then connect their ports in that order. Remove unused default nodes rather than leaving disconnected work.
3. Select Mapping, search its name and choose the required version. The editor binds the actual immutable mapping ID automatically.
4. Select Send, choose local-erp-orders and POST. Schema and supported connection choices also use catalogs instead of asking users to discover identifiers.
5. Use a unique workflow name, validate and save a version. Correct invalid property JSON before saving. Switching nodes/workspaces preserves pending drafts; loading another saved version asks before replacing an unsaved draft.
6. Execute with the synthetic JSON below, then use the execution's Message Monitor link. Verify Successful, the matching correlation/execution identity and actual node history. ERP receives one real POST; monitor persistence never dispatches another message.

```json
{"order":{"id":"SYNTHETIC-PHASE5-001","customer":"Synthetic Textile Buyer","total":"125.50","currency":"TRY","quantity":3}}
```

The verified five-rule example produces orderNumber, customerName, amount, currencyCode and quantity. Actual source/target names depend on the selected mapping. Missing required values produce a failed execution/monitor result and skip Send. A Viewer cannot design, access payloads or use administrative replay. Workflow-origin messages reject legacy retry/reprocess; inspect the execution and deliberately run the appropriate saved workflow instead.

The UI supports English/Turkish feedback. Drafts are in-memory for the authenticated SPA session; full reload/sign-out discards unsaved work. No browser-local sensitive workflow persistence or automatic business replay is introduced.

Evidence: [UI](UI.md), [independent QA](QA.md), [current test report](../TEST_REPORT.md). New automated tests are tests/e2e/phase5-user.spec.ts and WorkflowMonitoringTests.cs. The real owner-journey evidence is ignored; current public PNGs were regenerated on a fresh isolated synthetic workspace.
