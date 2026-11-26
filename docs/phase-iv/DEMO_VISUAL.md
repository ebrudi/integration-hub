# Demo visual evidence

All six actual outcomes were recaptured from the running local application on 2026-11-26 after the chronological message-history fix. The real UI child agent opened and inspected every outcome PNG. No mock data was injected into the browser and no screenshot was fabricated or retouched.

Use [the synthetic demo walkthrough](../DEMO_WALKTHROUGH.md) for data, setup, expected outputs and failure cases. Phase IV runtime evidence is the root-run **36-check Phase II** and **46-check Phase III** smoke suites; the six captures below show their persisted outcomes rather than replaying all six integrations again.

| Demo | Expected outcome | Actual visual result | Identity |
| --- | --- | --- | --- |
| A | Namespace XML order → saved mapping → RabbitMQ → ERP; orderId DEMO-1001. | PASS — [Successful](../../screenshots/phase4-demo-a.png) | `9300c5c8-15a5-4a6e-b330-36ff35f789c8` |
| B | Synthetic ORDERS D96A → structural parse → mapping → ERP; profile and order ID. | PASS — [Completed](../../screenshots/phase4-demo-b.png) | `bbad757c-e7db-4f92-8bc4-d7b24be556bc` |
| C | Pinned local SFTP → CSV → JSON; C01/C02 synthetic customer rows. | PASS — [Completed](../../screenshots/phase4-demo-c.png) | `397cd65a-97a6-400a-85a7-cac4423a348f` |
| D | Rejected ERP delivery → 10s/20s retries → DLQ → corrected replay → Successful. | PASS — [Successful](../../screenshots/phase4-demo-d.png) | `bb6e2201-27f3-4349-a9a5-3ae80bf8784c` |
| E | Manual and real interval-triggered SFTP workflow executions; schedule left disabled. | PASS — [Disabled; completed run history](../../screenshots/phase4-demo-e.png) | `7e52c426-8e7c-451c-bf1c-783f29904b8d` |
| F | Local SOAP response → saved mapping → JSON response property. | PASS — [Completed](../../screenshots/phase4-demo-f.png) | `7b5ec89f-01f9-40e9-bd9a-55544083a149` |

## What the evidence proves

A shows the actual namespaced XML source and mapped JSON order ID. D retains the three failed attempts, 10/20-second backoff, DeadLettered event, explicit operator replay and final Successful status in chronological order. B/C/F expose completed execution IDs, actual outputs and per-node results. E shows actual completed manual/timer run rows and was left disabled. Tokens, credentials and private keys are absent from tracked visual evidence.

A screenshot alone does not establish transport confirms, host-key verification or timer behavior. Those are the real smoke/integration assertions referenced above. The browser capture script only reads existing records and previews a local mapping; it does not erase content, enable a timer or create a new delivery.

## Designer evidence and scope

- [Mapping detail](../../screenshots/phase4-mapping-designer-detail.png): real schema/rule cards, backed by an actual successful preview.
- [Workflow focus canvas](../../screenshots/phase4-workflow-focus.png): real 100% viewport with readable node labels, connections and minimap.
- API-authored B/C/F definitions omit visual positions; actual saved `x`/`y` are zero. Callers must supply meaningful coordinates for a laid-out graph. Their outcome screenshots intentionally show genuine execution panels; they do not present an invented graph layout.
- All data is synthetic. Some server status identifiers remain English. No general EDI certification or production readiness is claimed.

Raw capture metadata and browser traces remain ignored under `artifacts` / `tests/e2e/artifacts`. Final UI matrix/regression status is maintained in [UI_AUDIT](UI_AUDIT.md) and the central test report.
