# Six local synthetic demos

Start with scripts/Start.cmd and open http://localhost:4280. The public Development login is documented in [README](../README.md). All examples run inside this project's Docker network. No public endpoint, paid API, real customer record or database reset is required.

All six scenarios were exercised against local synthetic services. A/D are covered by the passing Phase II35-check suite; B/C/E/F by the final Phase III46-check suite. [TEST_REPORT](TEST_REPORT.md) records exact results and remaining gates. RabbitMQ transports reference envelopes; the worker loads the stored message and applies its mapping after consumption before ERP delivery, rather than transporting the business JSON itself.

| Demo | Flow | Automated evidence entry point |
|---|---|---|
| A — Order integration | XML order → saved mapping → JSON → RabbitMQ → ERP mock | scripts/phase2-smoke.mjs; original API/browser suites |
| B — EDI integration | ORDERS → structural parser → mapping → ERP mock | scripts/phase3-smoke.mjs |
| C — File integration | Real pinned SFTP → CSV → Transform → JSON | scripts/phase3-smoke.mjs; ProtocolIntegrationTests |
| D — Error recovery | ERP rejection → delayed retry → DLQ → corrected operator replay | scripts/phase2-smoke.mjs; MessagingTests |
| E — Scheduled integration | Real interval scheduler → saved workflow → SFTP/API operation | scripts/phase3-smoke.mjs; OperationsPersistenceTests |
| F — SOAP integration | SOAP 1.2 request → XML response → mapping → JSON | scripts/phase3-smoke.mjs; ProtocolIntegrationTests |

## Preparation

Use Admin/Integration Developer to save definitions. Operator can execute/reprocess supported work; Viewer cannot mutate definitions or inspect message payloads. Seeded passwords are public synthetic defaults. Do not enter real credentials into payloads or schemas.

The API examples establish $base/$headers login variables and show each request contract. Choose unique names/idempotency keys when creating demo records. Definitions, messages and audit history are intentionally retained; tests do not delete persistent data. Scheduled demo records should be left disabled afterward.

## A — Order integration

1. Read [samples/xml/order.xml](../samples/xml/order.xml). Its root uses a namespace and includes OrderId, customer, lines and Unicode text.
2. Save a mapping with source Order.OrderId → target orderId, operation copy and required=true. Use the existing canonical XML business projection; this is distinct from the new ordered infoset.
3. In Message Monitor, submit the XML with target JSON, the saved immutable mapping ID, local ERP delivery enabled and asynchronous processing enabled.
4. Observe accepted Pending work, actual broker/worker progress and final Successful status. Inspect correlation ID, attempts/history and mapped orderId=DEMO-1001.
5. Submit with the same idempotency key and confirm the same message identity is returned.

```mermaid
flowchart LR
  XML[XML order] --> Mapping[Saved mapping]
  Mapping --> JSON[JSON order]
  JSON --> Outbox[Transactional outbox]
  Outbox --> Rabbit[RabbitMQ]
  Rabbit --> Worker[Worker]
  Worker --> ERP[Local ERP]
```

The original Phase II smoke applies a partner's saved mapping to real asynchronous XML work and verifies the ERP result. HTTP 202 alone is not success.

## B — EDI integration

1. In EDI Editor select the canonical ORDERS D96A example, or read [orders-d96a.edi](../samples/edi/orders-d96a.edi).
2. Parse it and inspect the actual segment/component tree. Change BGM document ID in the visual editor and serialize; corrupting UNT count demonstrates validation.
3. Save mapping rules for the canonical sample: profile → profile and segments.2.elements.1.0 → orderId.
4. Build Start → Transform(targetFormat JSON) → Mapping(saved version) → Send(local-erp-orders, POST) → End.
5. Run with source format EDIFACT and the ORDERS payload. Transform invokes the actual scoped parser; Mapping reads its structural JSON; Send reaches the local ERP.

Other examples cover INVOIC, DESADV, ORDRSP and X12 850/810/856/997. Exact grammar and synthetic fixtures are in [EDI profiles](edi/PROFILES.md). This demo is not general EDI standard certification; hardcoded segment indices describe its explicit sample.

## C — File integration

1. In Connections choose local-sftp-key. List files and find customers.csv, generated in the protocol mock's own volume.
2. Optionally upload [samples/csv/customers.csv](../samples/csv/customers.csv) under a simple new filename. File content is UTF-8 text; filenames cannot contain directories, traversal or non-ASCII characters.
3. Build Start → HttpRequest(connection local-sftp-key, operation download, fileName customers.csv) → Transform(targetFormat JSON) → End.
4. Save/run with a harmless JSON input such as {}. The request downloads from the real SSH/SFTP server, verifies its provisioned host fingerprint and passes CSV into the actual transformation engine.
5. Inspect the resulting array and node history. The password-authenticated local-sftp profile can run the same operation. FTP is available separately, visibly marked unencrypted.

The automated smoke uploads a uniquely named minimal CSV, lists/filters/downloads it through all file profiles, then runs the SFTP-to-JSON workflow. The broader existing CSV fixture contains email fields, so authorized inspection may mask those values; masking does not alter the runtime transformation input.

## D — Error recovery

1. Submit JSON payload 42 with target JSON, local ERP delivery and asynchronous processing enabled. It is valid JSON but intentionally fails the mock's object-shaped request contract.
2. Observe the real failed delivery, queued retries after 10/20 seconds and DeadLettered after the third attempt.
3. As Operator, correct the payload to an object such as {"orderId":"SYN-CORRECTED"} and reprocess.
4. Confirm a new dispatch generation, reset attempt cycle and final Successful state. Inspect the audit/message history.
5. Batch replay can select at most20 distinct eligible asynchronous messages. It returns Queued/Skipped/Missing per item and audits the batch; it is not a single all-or-nothing business transaction.

Broker DLQ retains historical envelopes after replay. Current database dead-letter count and physical broker depth therefore need not match. The actual isolated broker test additionally covers outage/reconnect and duplicate envelopes. ERP idempotency receipts are process-local.

## E — Scheduled integration

1. Reuse the saved SFTP workflow from C or a local HTTP workflow.
2. Create a disabled Interval schedule with expression 60, timezone UTC, selected immutable workflow version, sourceFormat JSON and payload {}.
3. Trigger manually and inspect its actual workflow execution ID and node results.
4. Enable it and wait for the next 60-second interval plus normal five-second scheduler polling. Inspect a new scheduled run record.
5. Disable it when done. Reuse an existing schedule for manual demonstrations rather than repeatedly filling the twenty-schedule local limit.

Cron supports numeric minute/hour/day/month/weekday fields, lists/ranges/steps and explicit timezone; it is not every cron dialect. Next-run timestamps are UTC instants. Missed intervals coalesce to one run; the bounded fenced lease protects the local execution window. Restart/lease persistence is covered separately by the operations tests, not inferred from a successful manual trigger.

## F — SOAP integration

1. Select local-soap11 or local-soap12 in Connections. Inspect its self-contained WSDL and choose Echo.
2. Send a synthetic text body; inspect the escaped request result and actual SOAP XML response. Choose Fault to see structured code/reason and real remote status handling.
3. Save a mapping EchoResponse.message → response, copy/required.
4. Build Start → HttpRequest(connection local-soap12, operation Echo) → Mapping(saved version) → End.
5. Run with JSON text. The SOAP service echoes that text inside XML; the existing XML business projection and mapping return {"response":"...original text..."}.

These operations do not generate arbitrary WSDL clients, fetch imports, expose credentials or implement WS-Security/attachments. All requests target the isolated mock.

## Additional workspace checks

Use Schema Management to version/validate the documented JSON/XSD/CSV/EDI subsets and associate immutable mapping/workflow IDs. JSON Schema remote references and XSD external imports/entities are rejected. XML Roundtrip can inspect and edit the separate ordered namespace/prefix model; source quote/whitespace/entity spelling is outside its fidelity guarantee.

Admin Settings retention has previews and a default-disabled explicit content-erasure gate: saving days alone never erases content. See [retention](phase-iv/RETENTION.md) and [current demo visuals](phase-iv/DEMO_VISUAL.md). Audit search and partner statistics use persisted application data. EN/TR and light/dark preferences persist locally; authentication does not.

```powershell
node scripts/phase2-smoke.mjs
node scripts/phase3-smoke.mjs
```

Run suites sequentially to respect login/API limits; tools may wait one real rate-limit window. The Phase III smoke enables its 60-second schedule only inside a try/finally section that disables it afterward. Final counts, measured timings, failures corrected and screenshots belong to TEST_REPORT and [UI verification](phase-iii/UI_VERIFICATION.md). Stop with scripts/Stop.cmd to preserve volumes.
