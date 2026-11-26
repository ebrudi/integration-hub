# Local synthetic demo walkthrough

Start with scripts/Start.cmd and open http://localhost:4280. Use only synthetic data. The Development admin account initially uses the public password documented in [README](../README.md). Preserve persistent volumes; this walkthrough does not require a public service, paid API or push.

1. Open Dashboard and Message monitor. Submit samples/xml/order.xml as XML to JSON, with local ERP delivery enabled. For asynchronous submission, observe Pending/Processing then the final state and history; acceptance alone is not delivery success.
2. Inspect the message as an operational role. Sensitive named fields are masked. Viewer sees metadata rather than payload/output. Write roles may explicitly reveal raw data; that access is audited.
3. Open Mapping studio. Preview a basic copy/number mapping, save a version and select that version on a message. Use the array/lookup examples in [API examples](API_EXAMPLES.md) for repeated lines and exact status translation. Tree/import-export UI acceptance is pending final browser evidence; use the established preview/save flow or API until recorded.
4. Open Workflow designer. Build Start → Validate → End, with requiredPaths=order.id. Validate, save and run with {"order":{"id":"SYN-1"}} as JSON. Inspect node status/timing and masked snapshots. Missing order.id demonstrates a controlled failure. Advanced examples can split an array, route each token through true/false edges and aggregate selected branches.
5. Inspect queue/outbox monitoring. Retryable broker delivery uses10/20-second waits and at most 3 attempts. The database dead-letter view shows current failed generations; broker historical dead letters can remain after replay. Zero BasicGet consumer count alone does not indicate worker failure.
6. Open EDI inspection or use the API. Parse samples/edi/orders-d96a-release-synthetic.edi and samples/edi/850-004010-custom-delimiters-synthetic.edi. View structural JSON/XML, then serialize the parsed model. Changing an envelope count/reference demonstrates validation. Other transaction types are rejected.
7. Create/edit a synthetic partner. Associate existing mapping/workflow versions and a configured local profile, then inspect statistics/history. History joins message source/target codes; these associations do not automatically run a workflow.
8. As Admin, create a synthetic user with a16+character password. Change its role/activity or reset its password; previously issued tokens become invalid. Do not deactivate/demote the signed-in administrator. Test a local connection profile; it is not an editable external endpoint.

The latest executed browser/API checks are in [TEST_REPORT](TEST_REPORT.md). This guide describes supported flows; it does not assert that every new UI path has passed a final combined suite. Stop with scripts/Stop.cmd to preserve volumes.



