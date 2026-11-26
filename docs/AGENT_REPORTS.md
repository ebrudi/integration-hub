# Agent reports

Updated 2026-11-26. Phase IV used root plus **three actual child agents**, with four concurrency slots. Eleven requested disciplines were grouped into real work packages; no eleven-agent claim.

| Actual agent | Disciplines / ownership | Independent review |
|---|---|---|
| root |Senior Architecture, Backend/Database, QA orchestration, Release Manager/Writer; retention policy/API/tests, cron/CSV fixes, shared Program/Compose/CI, final reports/Git |Protocol encryption/key-provider, backup/TLS/restore boundaries, integration and final evidence |
| phase4_security |Security, Independent Code Review, release/license QA; scanner/advisory/publication scripts, key-provider abstraction/protocol DI and tests |Other agents' retention, scheduler/schema/protocol/auth; publication history and notices |
| phase4_operations |Integration, Database, DevOps, operational QA; backup/restore/TLS/DR, protocol fixture build fix, unique-project clean install |Other agents' cron/CSV validators and broker/backup recovery assumptions |
| phase4_ui |UI/UX Auditor, Frontend, browser QA; web/E2E/screenshots and visual evidence |Earlier agents' keyboard, layout, busy/role/preview states and localization |

Ownership was explicit in phase-iv/OWNERSHIP.md. Root granted narrow protocol/DI and test-fixture changes; shared files stayed coordinated. Main auth-heavy API/browser/persistence windows were handed off; source freezes and SDK builds coordinated. Security agent reviewed root retention rather than only its own code. Operations found cron wildcard-day and header-only CSV bugs; root fixed and added meaningful regressions.

## Actual evidence

Final observed evidence:313 backend unit/16 integration,17 frontend unit/21 real Chrome,31+36+46 API,9 production and6 ERP cases passed. Defined regression495 plus49 operational checks totals544; repeated fresh-stack112 assertions are not double counted.60 actual PNGs include32 new, and180 new viewport/theme/language combinations passed. Current main proxy/persistence retained152 messages/66 mapping versions. Exact artifacts and scope belong to TEST_REPORT.

Earlier protocol fixture image build failed; same Dockerfile direct build passed and the test adapter was corrected without changing transport/security assertions. Root accidentally overlapped npm installation with E2E module loading, then reran sequentially. Fresh-install harness first retained a resolved main network name, then corrected names/ownership assertions; a later constrained startup health timeout was recorded. No failures were hidden by lowering security/business criteria.

Security scans: NuGet/npm and10 exact Python pins report zero entries in checked feeds. Initial Python TLS failures were resolved using strict-HTTPS Windows curl. OS assessment remains BLOCKED,0/7 images: three official Trivy mirrors failed; one bounded Grype archive attempt stopped on low speed. The existing SQLite passes read-only structure/age checks but lacks authenticated upstream content evidence. No TLS/hash/age bypass, original scratch mutation or deletion occurred. Git author privacy remains an owner gate.

Actual local source commits:7da4bcc core;da3619d recovery;9f80f00 timeline/proxy;9cbc6a9 UI/browser/screenshots. The final docs/security/CI checkpoint follows in actual git log. No push, public repository, source license, history rewrite, paid service, global Node/Codex change or other-project modification occurred. Historical Phase II/III ownership reports remain in their phase directories.
