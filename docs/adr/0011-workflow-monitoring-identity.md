# ADR0011: Observe real workflow execution without another delivery

Status: accepted for the local beta, 2026-11-27.

## Context

The executable workflow already performs its configured Send operation. Previously its execution existed only in workflow history, so a user's successful run could not be found in Message Monitor. Enqueuing another legacy message to populate the monitor would duplicate external effects.

## Decision

Create one workflow-origin monitored message atomically with the execution. Use the execution identity as message/correlation identity, record masked input and actual node/terminal outcomes, and keep execution/message terminal transitions transactional. A unique execution link and origin constraint enforce the relationship. An additive migration defaults historical ordinary messages to Message origin without rewriting payloads or existing histories.

The legacy dispatcher/outbox/processor/retry/reprocess paths explicitly reject workflow-origin messages. The engine remains the only Send path. Recovery fences stale interrupted executions and marks their monitored records failed without replaying side effects. Late completion cannot replace an already terminal recovered outcome. Existing historical executions are not fabricated into new records.

UI choices resolve immutable mapping/schema IDs through named catalogs. Pending raw node properties are validated before saving, and session drafts survive workspace navigation. Reload/sign-out discards unsaved memory; no persistent browser storage of sensitive graphs is added.

## Consequences and verification

One real ERP delivery yields one truthful monitored identity. Workflow retries must use an explicit future workflow-aware contract; legacy replay remains unavailable. Current unit/integration/runtime/Chrome tests cover real storage, success/failure/cancellation/interruption, idempotent completion, no legacy HTTP dispatch, Viewer payload denial, protected immutable mapping versions and actual ERP/monitor navigation.

This is bounded orchestration with actual outcome observation, not distributed exactly-once delivery or historical backfill. Source: WorkflowMonitorStore, WorkflowModule, MessagingDispatch and the WorkflowMonitoringTests fixture.
