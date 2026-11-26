# Phase II ownership and baseline

Baseline2026-11-26: Test.cmd exit0, E2E.cmd exit0;63backendunit+3integration+5frontendunit+5E2E+31APIchecks+6ERPtests=113tests/checks. Sixservices healthy,7localcommits, main branch. Onlyactualscreenshots refreshed duringbaseline.

Four real concurrent slots: root workflowengine/module/DevOps/integration; phase2_messaging existingHubDB/messageAPI/worker/RabbitMQ/securityimplementation; phase2_ui Angular/workflowcanvas/UX/localization/browserQA; phase2_edi_security isolatedEDIengine/fixtures/securityreview/product/docs. Eleven requesteddisciplines are covered by these actualworkpackages, not eleven simulatedagents.

Root Workflow uses separate additive WorkflowDbContext and migrationhistory in the samePostgreSQL database. Existing HubDbContext remains messagingagent-owned. Root owns API/Modules; messagingagent owns Program.cs and adds agreed module hooks. EDI agent owns Application/Edi and Edi*tests; root wires endpoints. No overlapping edits to sharedschema files.

No publication/license/globaltool/otherproject changes authorized. Publicsyntheticdemocredentials alreadyoccur in MVP history; securityreview must reportthis honestly and never fabricate absence/rewritehistory.
