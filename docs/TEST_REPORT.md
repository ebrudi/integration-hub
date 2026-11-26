# Phase V test report

Date: 2026-11-27. **579 passing tests/checks = 506 regression cases + 49 operational checks + 24 new real-runtime assertions.** Final counted suites have zero failed/skipped cases. Earlier failed/incomplete attempts are disclosed below. This is not production certification or a zero-CVE claim.

Historical reference: [Phase IV 544-check report](test-history/phase-iv-2026-11-26.md). Its seven services,60 PNGs and19 commits were inspected. All original suite members were rerun; the existing project/data were preserved.

## Final regression

| Suite | Actual result | Ignored evidence |
|---|---|---|
| Release solution build | PASS, zero warnings/errors,12.15s | artifacts/phase5/final-solution-build.log |
| Backend unit | 313 passed,zero failed/skipped,1s | artifacts/phase5/final-backend.log; final-backend/*.trx |
| PostgreSQL/protocol integration | 23 passed,zero failed/skipped,1m14s | Same final-backend log/TRXs; seven new monitor tests |
| Angular AOT | PASS,666701 JavaScript bytes | artifacts/phase5-ui-build-final.log |
| Frontend unit | 19 passed,native0 | artifacts/phase5-ui-unit-final.log |
| Real Chrome | 23 passed,0 unexpected/skipped/flaky,749200.352ms | artifacts/phase5-ui-release-e2e.log; tests/e2e/results.json |
| Original API | 31 passed,1246ms | artifacts/phase5/final-smoke.log |
| Phase II API | 36 passed,99217ms | artifacts/phase5/final-phase2-smoke.log |
| Phase III API / A-F | 46 passed,69890ms | artifacts/phase5/final-phase3-smoke.log |
| Production identity | 9 passed,native0,19181ms | artifacts/phase5/operational-final/production-identity.log |
| ERP contract | 6 passed,native0,0.089s test time | artifacts/phase5/operational-final/erp.log |

Regression arithmetic:313+23+19+23+31+36+46+9+6=**506**. Final API/browser runs used an isolated final-image synthetic workspace. Final backend tests rebuilt the current Alpine protocol Dockerfile and retained real HTTP/SOAP/FTP/SFTP/wrong-key/wrong-pin assertions. Auth-heavy suites ran sequentially, respecting actual rate limits.

## Operations and new runtime checks

| Suite | Count/result | Evidence under artifacts/phase5 |
|---|---|---|
| Backup crypto/filesystem guards | 6 PASS | operational-final/backup-unit.log |
| Authenticated isolated backup/restore | 14 PASS,29087ms | operational-final/backup-restore.log |
| Trusted local TLS | 5 PASS,3120ms | operational-final/tls.log |
| Fresh patched-image Compose direct controls | 17 PASS | operational-final/clean-install.log |
| Actual backend IP/DNS replacement | 5 PASS,7205ms | operational-final/dns.log |
| Fail-closed production configuration | 2 PASS,481ms | operational-final/production-config.log |
| Workflow success/failure/actual monitor | 14 PASS | qa-workflow-api.log |
| Viewer payload/replay restrictions | 4 PASS | qa-viewer-final.log |
| Main API recreation/browser recovery | 6 split assertions PASS | qa-restart-final.log + qa-restart-continuation.log |

Operations49=6+14+5+17+5+2. New runtime24=14+4+6. **506+49+24=579**. The clean harness reports20 checks:17 direct plus three suite-exit checks. Its repeated31+36+46=113 API assertions are not counted again. The earlier actual-owner focused2 Chrome cases are included in final23, not extra tests.

Fresh installation used exact final image IDs, exclusive new networks/volumes and four hub migrations including the canonical monitoring ID. Authentication, positive retention and A-F passed; main retention remained off. This is local fresh-volume evidence, not an independent clean-machine human installation.

## Separate gates, not added to579

- Actual owner v1/five rules loaded unchanged; Start/Mapping/Send/End selected its real immutable mapping and local-erp-orders POST, validated/saved/ran and opened the actual successful monitor record. All five mapped values and original fingerprint were asserted.
- All81 pre-existing mapping fingerprints remain unchanged. Patched rollout preserved every volume identity, broker hostname/node and all65 ERP receipt IDs/payloads. Native persistence exit0 retained181 messages/81 mapping versions, workflow/user/partner/schema/schedule/history/retention and pinned encrypted SFTP/proxy access.
- Seven patched main services healthy. Independent live platform/config matching transfers reviewed scans to the exact deployed images: zero Critical/High,67 Medium,28 Low,one Unknown remain.
- Official Trivy layer SHA256, extracted DB rehash and freshness pass without bypass. Original3.65GB Grype scratch remains ignored/untouched.
- NuGet/npm/ten exact Python pins and87/103/10 license inventories pass within checked feed scope.
-67 genuine PNGs;58 regenerated on isolated synthetic fixtures. Six new images,nine older exceptions and full mapping registry were visually reviewed. Owner proof stays ignored; historical screenshot metadata requires owner review.
- Bounded performance, local docs/index/diff and privacy checks are separate gates, not inflated test counts.
- Hosted CI, universal PII/proprietary absence, independent clean-machine installation, full broker restore and production HA/KMS/rotation/offsite DR remain NOT TESTED.

## Earlier failures and corrections

1. Workflow fixtures reused a unique name/version and incorrectly addressed an old short-timestamp migration. Synthetic version increments and EF migration-name resolution fixed the fixtures; old migration history was preserved.
2. Old migration-count expectation3 became exact4 plus canonical new-ID and preserved legacy payload/origin assertions. No criterion was weakened.
3. A browser selector matched global/inline notices; scoping the loaded banner retained all five-rule/scroll/output criteria.
4. Viewer expectation confused redaction with denied access; final tests require payloadAccess=false and null body/output, with unchanged authorization.
5. API recreation first polled an invalid proxied health URL; a later attempt logged three preservation assertions then exited without readiness diagnostics. The explicit read-only continuation passed three actual health/login/friendly-error assertions,native0. Six split assertions are counted; no original complete-script PASS is claimed.
6. Initial official scanner downloads timed out. Bounded resume completed; only verified hashes/freshness were used. Multi-alias export metadata normalization preserved actual image blobs and matched platform/config identity.
7. Initial exact fleet had18Critical/298High occurrences. Pinned patches,signed libxml2,rebuilt gosu and minimized Python runtimes cleared Critical/High in rescans; residual findings remain reported.
8. All-binary installation rejected pure-Python pyftpdlib's source distribution. Native-wheel requirements now target actual native packages; the unchanged pinned FTP package builds normally.
9. A capability-dropped root helper could not read the broker owner's cookie; using its actual numeric owner/read-only access fixed backup without extra privilege. Default Docker logging may retain raw archive output: future helpers disable logging, existing cleanup is BLOCKED awaiting owner approval.
10. PowerShell misclassified normal Docker progress stderr. Native capture established persistence exit0; the ambiguous attempt remains recorded.
11. A stale random fixture API port caused ECONNREFUSED. Deriving the actual owned binding fixed it; all31/36/46 final suites passed without main fallback.

## Reproduction and boundaries

Use Test.cmd/E2E.cmd and named operational scripts. Backend: dotnet build/test IntegrationHub.slnx --configuration Release --no-restore. Frontend uses pinned Docker Node22. Serialize npm/build, browser/auth and maintenance windows. Never use main for positive retention/restore.

Raw evidence remains ignored. No push, public repository, final license, history rewrite, original volume deletion, global tool change or other-project modification occurred. Current verdict: [release gates](RELEASE_READINESS.md). Details: [QA](phase-v/QA.md), [UI](phase-v/UI.md), [security](phase-v/SECURITY.md), [performance](phase-v/PERFORMANCE.md), [fresh workspace](phase-v/ISOLATED.md).

Final evidence reconciliation independently parsed both final TRX files, Playwright expected/unexpected/skipped/flaky counters, native API/operation logs and67PNG paths: artifacts/phase5/quality-summary.json. Final local Markdown validation:87 files,199 local targets,0 issues;63 external targets deliberately skipped. Final main retention read-only check:execution disabled,0 applied batches. The synthetic final-image workspace is stopped with its volumes/configuration retained; main7 remain healthy.

After the patched main rollout and final persistence/digest checks, root also performed a real installed-Chrome administrator sign-in through the final main Nginx/API:PASS,native0. Screenshot remains ignored at artifacts/phase5/final-patched-main-login.png. This repeated sign-in is not added to579 or67 public PNGs.
