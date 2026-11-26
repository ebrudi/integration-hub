# Phase IV test report

Date: 2026-11-26. **495 regression cases plus 49 operational checks passed: 544 total.** Final counted suites have zero failures/skips/flaky cases. Earlier failed attempts and their corrections are recorded below. Container OS security remains BLOCKED; this total is not a vulnerability clearance or production certification.

Historical baseline: [Phase III 473-check report](test-history/phase-iii-2026-11-26.md). Original 14 commits, 28 PNGs and seven healthy services were inspected; all original suite members were re-executed.

## Final regression suites

| Suite | Observed result | Ignored local evidence |
|---|---|---|
| Release solution build | PASS; zero warnings/errors, 14.83 s | artifacts/phase4-release-build.log |
| Backend unit | 313 passed, zero failed/skipped, 1 s | phase4-final-dotnet.log |
| Real container integration | 16 passed, zero failed/skipped, 1m20 s | phase4-final-dotnet.log; phase4-final-dotnet/phase4-final.trx |
| Strict Angular AOT | PASS; 655046 JavaScript bytes, pinned Docker Node 22.22.0 | phase4-ui-build-unit.log; web image build logs |
| Frontend unit | 17 passed, native exit0 | phase4-ui-unit-confirm.log |
| Real Chrome E2E | 21 passed, zero unexpected/skipped/flaky, 758927.823 ms | phase4-ui-release-e2e.log; tests/e2e/results.json |
| Original API smoke | 31 passed | phase4-release-legacy-api.log |
| Phase II API smoke | 36 passed, including new chronological recovery assertion | phase4-release-phase2-api.log |
| Phase III API / A-F | 46 passed; actual local protocol/broker/timer/ERP operations | phase4-release-phase3-api.log |
| Production identity isolation | 9 passed with random isolated identities/keys | phase4-final-production.log |
| ERP runtime contract | 6 passed after probe correction, 0.093 s | phase4-final-erp-healthfix.log |

Regression arithmetic: 313 + 16+17+21+31+36+46+9+6 = **495**. The last API-only history projection was covered by the latest 31/36/46 HTTP suites and full21 Chrome run; Application/Infrastructure unit/integration source remained unchanged. The explicit TRX filename was overwritten by the second test project; integration TRX and the complete console log preserve16/313 results respectively.

## Additional operational checks

| Suite | Count / observed result | Evidence |
|---|---|---|
| Backup cryptography/filesystem guards | 6 passed | phase4-backup-unit.log |
| Authenticated isolated backup/restore | 14 passed, 120429 ms; exact API digest recorded | phase4-backup-restore-final.log; phase-iv/BACKUP_RESTORE.md |
| Local TLS example | 5 passed: configuration, trusted request, untrusted rejection, TLS1.2/TLS1.3 | phase4-tls-check.log |
| Fresh local Compose direct controls | 17 passed; seven fresh services, three migrations, auth/retention/isolation | phase4-clean-install-final2.log |
| Actual backend-IP/DNS recovery | 5 passed; unrestarted web reaches replacement API | phase4-nginx-dns-check.log |
| Production configuration | 2 passed; absent secrets rejected, ephemeral private values validate | phase4-production-config.log |

Operational arithmetic: 6+14+5+17+5+2 = **49**. Fresh install also reran31+35+46 existing smoke assertions:17 direct+112 repeated =129 distinct fixture checks, 332898 ms. Those112 are not added again to544. The subsequent new main timeline assertion is counted once in the36-case suite. The fresh fixture reused an existing frontend image; it is not an independent clean-machine/checkout installation.

## Separate quality gates (not added to544)

- Main restart/proxy persistence PASS:152 messages,66 immutable mapping versions, workflow/user/partner/schema/schedule/history/retention and encrypted pinned SFTP state retained. Evidence: phase4-final-persistence-proxy.log.
- Main retention safety PASS: zero RetentionApplied batches and zero erased-content markers; positive erasure was isolated only. Evidence: phase4-main-retention-safety.json.
- Seven current Compose services healthy; only API5180/web4280 publish loopback ports. Persistent application volumes preserved.
- A-F runtime outcomes PASS; six actual persisted-result captures/IDs are in [DEMO_VISUAL](phase-iv/DEMO_VISUAL.md).
-180 new workspace/viewport/theme/language combinations plus the preserved 75-view case passed. There are60 genuine PNGs,32 new. These are not255 additional test cases.
- NuGet/npm audits report no advisories; official PyPI exact-version queries verified10 pins with zero advisory entries. Feed scope/cache limitations remain.
- License inventory coverage PASS:87 NuGet,103 npm,10 Python entries with third-party notices.
- Grype SQLite quick_check PASS, read-only,16 MiB cache,62.479 s; upstream archive/raw-file authenticity remains BLOCKED. No OS image CVE result: **0/7 scanned**.
- Bounded final-index/history publication scan, local Markdown links and Git diff checks PASS; see SECURITY_AUDIT and final ignored artifacts. Arbitrary PII/proprietary provenance is not universally provable.
- Hosted CI, independent human installation, production HA/load/offsite DR/public TLS/KMS are NOT TESTED.

Focused key-provider6 and retention2 runs are already included in backend totals. Baseline 473, repeated main/fresh smokes, screenshot counts, health/performance/feed queries and earlier reruns are not added to544.

## Failures and corrections

1. Original protocol integration failed in Testcontainers' image-build adapter. The same Dockerfile built with Docker CLI; a bounded real unique-tag build with complete diagnostics replaced only the adapter. HTTP/SOAP/FTP/SFTP/wrong-key/wrong-pin assertions remained intact. Final 16 passed.
2. Root overlapped npm installation and E2E module loading once. Sequential rerun restored the original 18. Another focused invocation omitted process-local NODE_PATH; launcher-equivalent environment corrected it.
3. Fresh attempt1 retained a resolved main network name and failed ERP receipt matching. It is FAIL, not isolated proof. Fresh random DB/broker credentials prevented main writes; synthetic ERP requests may have reached the main mock. Explicit name/ownership guards fixed isolation.
4. Fresh attempt2 failed health startup deadlines. Fixture-only startup grace/health subprocess budget was documented; final 129 fixture assertions passed and only its project stopped. Volumes remain.
5. Main persistence initially failed ERP health: urllib imports alone took5.013 s against the unchanged3 s probe deadline while HTTP200 worked. A lightweight128-byte bounded loopback status probe fixed overhead. All34 prior synthetic receipts were preserved/compared during recreation; six ERP and persistence checks passed.
6. Actual browser login502 exposed Nginx's cached old backend IP after recreation. Fixed internal Docker DNS resolution passed five isolated actual-IP replacement checks and final 21.
7. First full new browser run had20 passed/1 failed: Partners391px at390px. Intrinsic association field widths were fixed locally; exact390px criterion and all existing18 tests were preserved. Final 21 passed with no retries/flaky/skips.
8. Keyboard immediate DOM sampling was replaced with an eventual exact-coordinate assertion; no target was relaxed. PowerShell npm-notice stderr was distinguished from native exit0; no npm update occurred.
9. An early no-build benchmark used an old copied Application assembly because the benchmark is outside the solution. The final benchmark rebuilt current references; earlier measurements were superseded.
10. Three official Trivy mirrors timed out. An additional bounded Grype archive attempt stopped on low speed; only structural local-DB evidence exists. No fake import metadata, checksum/age/TLS bypass or zero-CVE claim.
11. Python TLS failures were resolved through strict-HTTPS Windows curl; the reproducible10-pin refresh passed.

## Reproduction and boundaries

Use Test.cmd, E2E.cmd, production-security-check.mjs and the operational scripts documented in phase-iv. Serialize auth-heavy/runtime suites; finish npm-ci/build before browser tests. Persistence restarts main services and requires an exclusive mutation/browser window. Do not execute positive retention or restore against main data.

Build/tests: dotnet build/test IntegrationHub.slnx --configuration Release --no-restore. Frontend: pinned Docker Node 22 build/npm test. Runtime: smoke.mjs, phase2-smoke.mjs, phase3-smoke.mjs, production-security-check.mjs, persistence.mjs, phase3-performance.mjs. Recovery: backup unit tests, backup-restore-check.mjs, tls-check.mjs, clean-install-check.mjs, nginx-dns-check.mjs, production-config-check.mjs. Review: docs-check.mjs, security-publication.py, security-python-advisories.py.

No existing data/volume deletion, history rewrite, global tool change, public push, final license choice or paid service occurred.

Root independently parsed the actual logs and final Playwright JSON to verify495+49=544 and60PNG files; evidence: artifacts/phase4-quality-summary.json. Final local documentation check resolved175 targets across77 Markdown files;58 external targets were deliberately skipped.
