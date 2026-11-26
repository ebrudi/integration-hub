# Release readiness - v0.1.0-beta

Updated 2026-11-26. **HOLD for public release.** Local declared-scope quality gates pass; OS vulnerability clearance and owner decisions remain open. No production certification, public repository, push, tag or source license grant is claimed.

| Gate | Status | Evidence / boundary |
|---|---|---|
| Original baseline preserved | PASS |473 original suite members revalidated; working data retained |
| Backend build/unit/integration | PASS |0 warnings/errors;313 unit + 16 real integration |
| Frontend strict build/unit | PASS |655046 JS bytes;17 units |
| Final real Chrome | PASS |21/21;0 failed/skipped/flaky;180 new combinations |
| Main API / A-F demos | PASS |31+36+46; actual broker/retries/timer/protocols/ERP |
| Production identity isolation | PASS |9 isolated checks; no production owner provisioning claim |
| Production environment configuration | PASS |2 fail-closed configuration-only checks |
| Backup/restore | PASS |6 guards+14 real isolated recovery checks; exact digest/scope documented |
| TLS example | PASS |5 local configuration/trust/protocol checks; no public deployment |
| Manual retention | PASS |Admin-only signed/capped approval, default off; positive tests isolated |
| Main retention safety | PASS |0 applied batches/erased payloads in preserved main environment |
| Fresh local Compose | PASS |17 direct+112 repeated API assertions; fresh network/volumes/3 migrations; existing web image |
| Independent clean-machine human install | NOT TESTED |No separate machine/checkout used |
| Restart persistence/proxy | PASS |152 messages/66 mapping versions and encrypted pinned SFTP retained |
| Actual IP-change recovery | PASS |5 isolated checks; web not restarted |
| Performance smoke | PASS |Measured small local API/engine/queue/SQL scope; not a capacity gate |
| NuGet/npm/Python advisories | PASS |Checked feeds report0;10 exact Python versions verified |
| Scratch SQLite structure/age | PASS |Read-only quick_check; current embedded schema/build |
| Trusted advisory DB integrity | BLOCKED |Whole archive/raw-file upstream digest not verified |
| Seven OS image assessments | BLOCKED |0/7 scanned; unknown OS CVE exposure |
| Publication inventory | PASS |Bounded current/history known-prefix/name/size review; no real secret identified |
| Universal PII/proprietary-code absence | NOT TESTED |Pattern review cannot establish every possible provenance claim |
| Author metadata privacy | BLOCKED |One non-noreply author identity requires owner disclosure/privacy decision |
| Dependency notices | PASS |87 NuGet/103 npm/10 Python inventory coverage |
| UI/screenshots | PASS |60 genuine PNGs; actual desktop/tablet/mobile and EN/TR light/dark evidence |
| Local documentation/diff | PASS |Local path/anchor checker; external URLs not comprehensively fetched |
| Hosted GitHub Actions | NOT TESTED |SHA-pinned definition reviewed; no remote run/badge |
| Final MIT/Apache source license | BLOCKED |Owner choice pending |
| Repository/visibility/push/release | BLOCKED |Owner approval pending; no external write |
| Production KMS/rotation/public TLS/HA/offsite DR/SLO | NOT TESTED |Local extension/rehearsals only |

There are **495 regression cases + 49 operational checks= 544 passed**, with earlier resolved failures retained in TEST_REPORT. A clean local beta is not equivalent to trusted OS security clearance or production readiness. Broader standards/dynamic localization/connector limits remain in KNOWN_ISSUES.

Before any external write, review the exact final index/history/screenshots/notices, resolve the OS scan blocker or explicitly assess/accept the risk with owner authorization, and obtain license/privacy/visibility/push decisions. Never rewrite history or delete rejected scratch automatically.
