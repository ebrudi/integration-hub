# Phase III ownership

2026-11-26. Baseline Git tree was clean with 10 real commits, 15 PNGs and six healthy services. All 311 Phase II tests/checks were rerun successfully before existing feature edits. Final local beta results and source freezes are in TEST_REPORT and CHECKPOINT; seven services now include the internal protocol mock.

Four real concurrent slots: root plus three actual children. Twelve requested disciplines are grouped, not represented as twelve agents.

| Actual agent | Disciplines | Exclusive ownership |
|---|---|---|
| root | Lead Architect, Database, DevOps, Performance, QA coordination, Technical Writer | Scheduler/schema application/domain/context/API; Program/workflow hooks; Compose/CI/scripts; final reports/commits |
| phase3_protocols | Integration Protocol, Backend, Security, protocol QA | Application/Protocols, Infrastructure/Protocols, ConnectionV3Module, protocol mocks/tests; Infrastructure.csproj/package locks by narrow grant |
| phase3_edi_xml | EDI Specialist, Integration, QA, protocol documentation | Application/Edi; new XmlRoundtrip codec/endpoints/tests; EdiEndpoints; synthetic EDI fixtures and EDI_XML report |
| phase3_ui | Frontend, UI/UX, browser QA | Web/E2E/screenshots and UI_VERIFICATION report |

Existing source edits wait for the corresponding baseline suite; new isolated files may be prepared. Root wires shared Program/workflow files. Communicate exact contracts before dependent UI work. Preserve prior migrations/data; separate additive operations context is root-owned. No public push, final license choice, global tools/Codex/other projects, paid services or volume deletion.
