# Phase V independent security checkpoint

Date: 2026-11-26 UTC / 2026-11-27 Europe/Istanbul. No main authentication/restart/mutation, application-data erasure, history rewrite, generated-key exposure or scanner scratch deletion was performed by this agent.

| Check | Status | Evidence |
|---|---|---|
| NuGet transitive graph | PASS within feed scope | `dotnet list IntegrationHub.slnx package --vulnerable --include-transitive --format json --no-restore`, exit 0, seven listed projects, no vulnerable entries |
| npm lock audit | PASS within feed scope | Pinned Node 22.22.0 Alpine container, CPU1/memory512 MiB, readonly frontend mount; `npm audit --json`, exit 0, all counts zero |
| Python exact pins | PASS within feed scope | `python scripts/security-python-advisories.py`, ten official PyPI version JSONs, zero advisory IDs, 13.417 seconds |
| Publication privacy/catalog | PASS within declared scope | See LICENSE_PRIVACY.md; author disclosure remains owner-gated |
| Grype trusted recovery | BLOCKED, superseded by verified Trivy | Preserved raw scratch still lacks authenticated exact content hash; no fake import metadata |
| Trivy host-download recovery | PASS | One root-authorized bounded resume completed; exact 145,422,682-byte OCI layer SHA-256 verified; schema/freshness/layout checked; official Trivy opened the BoltDB offline |
| Seven exact OS image scan executions | PASS | All seven runnable platform/config digests matched their local archives and scan reports; network disabled, no Docker socket |
| Critical/high vulnerability release gate | PASS within checked DB scope | Final healthy deployed images match reviewed patched artifacts: zero critical/high; 67 medium,28 low,1 unknown remain |

Ignored package artifacts: `phase5-nuget-audit.json`, `phase5-npm-audit.json`, `phase5-python.log` (the reused Python script writes `phase4-python-curl-audit.json`). A feed's empty result does not clear OS/native libraries or unknown vulnerabilities.

## Bounded database recovery

The ignored 3,648,778,240-byte Grype SQLite file and all old scanner caches remain untouched. Phase IV read-only structure/age proof does not establish upstream authenticity. The freshly retrieved official `latest.json` still identifies schema 6.1.10/build 2026-11-26 06:22:34 UTC and the same compressed archive SHA-256. Four concurrent strict-HTTPS 1 MiB ranged probes confirmed HTTP 206/content ranges: two timed out at 15 seconds and two finished around 12 seconds. Observed aggregate rate implies roughly seventeen minutes for the archive, so no new whole Grype transfer/import was attempted.

Windows curl can reach the official Trivy public mirror even though previous container Go-based DB downloads timed out. The mirror OCI manifest identifies a 145,422,682-byte DB tar+gzip layer, digest `sha256:d4596e8a5cfcaedee3741d685ceb916fc761d67be53981771e6e28b35d3be87b`, created 2026-11-26 19:14:31 UTC. A bounded 1 MiB range probe completed in 2.060 seconds at 508,901 bytes/second. One full strict-HTTPS transfer used a 360-second maximum, 256 MiB limit, 64 KiB/s twenty-second low-speed guard and a unique ignored destination. It stopped at the time limit with curl exit 28, 95,440,824 bytes received and observed 265,113 bytes/second. Root authorized exactly one additional bounded 300-second resume of that new artifact. HTTP 206 returned the exact suffix range 95,440,824-145,422,681/145,422,682; 49,981,858 bytes completed in 158.725 seconds. Whole-layer SHA-256 matched the trusted official manifest exactly before any extraction.

`python scripts/security-phase5-verify-db.py` independently rechecked the whole hash and a strictly allowlisted two-file archive with bounded uncompressed sizes. Metadata schema is 2, UpdatedAt 2026-11-26 19:04:08 UTC, NextUpdate 2026-11-27 19:04:08 UTC; age was below 48 hours and next-update was unexpired. Derived raw DB SHA-256 is `80b72081e35c6d7fb3df5897576145d15ffaa6c9843d02df2e68c25b99eb7d7f`. Only then were the two public advisory files extracted into a new project-labelled native volume, `integrationhub_trivy_verified_phase5`. Official pinned Trivy 0.76.2 successfully opened/read the BoltDB during the scans. No update/verification/age checks were bypassed and no source, SBOM or image was uploaded.

Primary guidance and prior source-level integrity analysis remain linked in `docs/phase-iv/SECURITY_SCAN.md`. Phase IV's failed attempts remain historical; verified Trivy recovery supersedes its OS-scan initialization blocker. Raw transfer/manifest/scan records stay ignored. Scan completion is not security clearance.

A separate read-only native-volume hash matched the raw DB SHA-256 derived from the authenticated archive exactly; see ignored `phase5-verified-native-db-hash.log`. No scanner DB file was modified during that check.

## Seven-image initial findings and remediation handoff

All scans used `aquasec/trivy:0.76.2` (digest recorded in Phase IV), CPU 1, memory 1 GiB, nonroot UID/GID 65532, all capabilities dropped, no-new-privileges, readonly root/DB/archive, temporary bounded filesystem and `--network none`. There was no Docker socket mount. `--offline-scan --skip-db-update --skip-java-db-update --scanners vuln` is the documented offline workflow after trusted DB verification, not an integrity bypass. Initial PostgreSQL startup raced the still-running DB extraction and correctly failed closed; after extraction completed the unchanged scan succeeded.

| Service / exact initial runnable platform prefix | Critical | High | Medium | Low | Unknown | C/H gate |
|---|---:|---:|---:|---:|---:|---|
| PostgreSQL / e19c5d72436d | 1 | 58 | 60 | 39 | 1 | FAIL |
| RabbitMQ / cbd461e05589 | 0 | 7 | 21 | 36 | 0 | FAIL |
| ERP mock / 9abcc9cba72f | 2 | 26 | 35 | 37 | 0 | FAIL |
| Protocol mock / 198818a4a99b | 6 | 126 | 214 | 146 | 18 | FAIL |
| API / dfc7dfa012ba | 0 | 0 | 18 | 6 | 0 | PASS |
| Worker / 5dca6ad7df0f | 0 | 0 | 18 | 6 | 0 | PASS |
| Web / a64cb8b59910 | 9 | 81 | 122 | 101 | 2 | FAIL |

These are occurrences across package/target results, not unique product defects: 12 distinct critical advisory IDs and 125 distinct high IDs. All seven current container platform manifests were rechecked against archive manifests and report config ImageID fields. Exact IDs/package fixes are in ignored `phase5-all-seven-summary.json`.

Docker 29 included a historical protocol `phase3` alias despite exporting the current tag. Its first scan correctly failed the single-image input requirement. A new archive selected only the verified current OCI/Docker manifest/config while preserving exact referenced layer blobs and the original archive; the subsequent scan completed. No image contents, detection criteria or advisory exclusions were changed.

Critical paths include PostgreSQL `/usr/local/bin/gosu` built with Go 1.24.6, obsolete OpenSSL packages in ERP/protocol/web, Nginx 1.28.2 and protocol Perl packages. Root owns patched pinned bases and a gosu rebuild; this agent changed no Dockerfile/Compose/application dependency. The official PostgreSQL 17.12 candidate remains major 17 and scanned at 1 critical/26 high (37 medium/7 low/1 unknown): gosu's Go runtime plus Alpine libxml2 2.13.9-r2 needing 2.13.9-r3 remain. It is a candidate scan, not a deployed fix.

Primary remediation references: [PostgreSQL version policy](https://www.postgresql.org/support/versioning/), [November security minor releases](https://www.postgresql.org/about/news/postgresql-187-1712-1616-1520-1425-and-19-rc-2-released-3442/), [gosu releases](https://github.com/tianon/gosu/releases), [Go security release history](https://go.dev/doc/devel/release), [RabbitMQ support lifecycle](https://www.rabbitmq.com/release-information). Gosu 1.20's official binary is still built with Go 1.24.6; selecting only a new gosu version does not clear its embedded-runtime findings. The exact official 1.20 source archive SHA-256 fetched during review is `207a2045e890d3ca3326027c5f585733085960b401a49dbc00e3bb628c054cf8`. Rebuild with a patched pinned toolchain (current verified Go 1.27.4), preserve its upstream license/module sums, and rescan. RabbitMQ 4.2.9 is a same-line patch candidate; 4.2 community support has ended, so a separately planned supported-line upgrade remains relevant. No high/critical advisory was waived or ignored.

Reproduction: `python scripts/security-phase5-scan.py SERVICE...`; candidate scans use `--candidate LOCAL_IMAGE_TAG UNIQUE_LABEL`. It refuses stale/unverified DB metadata and verifies exact runnable platform/config membership before scanning. Scan records distinguish candidate targets from running services. Newly deployed fixed images require new captures/archives and final rescans before the current gate can change.

## Independent review of the new UI increment

Read-only review covered `api-client.ts`, `api-errors.ts`, `main.ts`, `app.html` and `workflow.ts` changes. Error normalization limits displayed diagnostics to bounded plain text, suppresses proxy/server HTML and uses Angular interpolation rather than HTML injection. Hidden workflow state is explicitly destroyed/reset on logout; no durable authentication storage was introduced. Mapping version IDs are ordinary identifiers copied through the clipboard, and import size limits remain. Workflow drafts remain string-valued JSON with server-side validation; the change introduces no arbitrary code execution. No new security blocker was established by this source review. Actual new browser acceptance results belong to UI/QA, not this source inspection.


## Patched base candidates (before deployment)

| Candidate | Critical | High | Other results | Decision |
|---|---:|---:|---|---|
| PostgreSQL 17.12 Alpine / f9cf3e1f0066 | 1 | 26 |37 medium,7 low,1 unknown|Rebuild gosu and patch libxml2, then rescan |
| Python 3.13.18 Alpine / 9ef1a599f863 | 0 | 5 |9 medium,5 low|Unused pip vendor code remains vulnerable |
| Nginx 1.30.8 Alpine / 8eb04fe3b385 | 0 | 0 |4 medium|Base clears C/H; final web image still needs scan/runtime regression |
| RabbitMQ 4.2.9 Alpine / 1427f0740d94 | 0 | 0 |7 medium,4 low|Same-line patch base clears C/H; persistence/real queue regression remains |

Python's five high findings are actual pip 26.2.2 vendored msgpack1.1.2, urllib3 2.7.0 and setuptools70.3.0; runtime distribution inspection reports pip only, and its vendor.txt confirms embedded copies. Installing separately patched packages would not repair the vendored copies. Official pip26.3 source fixes msgpack/urllib3 but still vendors setuptools70.3.0. A bounded whole-wheel download timed out and was not accepted; the tiny official source vendor list was read successfully. Root is evaluating removal of unused installer code from final runtime while preserving all ten application packages and upstream notices. That is legitimate artifact minimization only if the vulnerable code is actually absent and the resulting image/transport behavior is verified; no scanner exclusions are permitted.

### Signed libxml2 availability recovery

The official Alpine v3.24/x86_64 package page lists libxml2 2.13.9-r3, but root's signed index initially offered r2 and three bounded host index fetches timed out/TLS-failed. A direct HTTPS download from the same branch/architecture succeeded:

`https://dl-cdn.alpinelinux.org/alpine/v3.24/main/x86_64/libxml2-2.13.9-r3.apk`

SHA-256: `8b37229c4761cf0eef5089045283526ef43bf335073050515010d34a313186ed`.

In a separate read-only/network-disabled PostgreSQL17.12 container, `apk verify -v /input/libxml2.apk` returned OK using the installed upstream trusted keys. `apk add --simulate --no-network /input/libxml2.apk` resolved a single r2-to-r3 upgrade with all dependencies already satisfied. No actual main package update occurred, no unsigned package was accepted and no cross-branch/ABI repository was used. The verified URL/hash applies only to x86_64; root's Dockerfile must enforce that target architecture or separately verify other architecture artifacts. Evidence: `phase5-libxml2-apk-verify.log`. The image candidate still needs the actual install, rebuilt helper and rescan before any fix is marked complete.


## Final patched candidate results

These are completed candidate scans, not a claim that main has already been deployed or that runtime/persistence tests passed.

| Final candidate image index prefix | Critical | High | Medium | Low | Unknown |
|---|---:|---:|---:|---:|---:|
| Secure PostgreSQL17.12 / 7e43406d38e9 |0|0|6|4|1|
| ERP mock / 37884c5a860a |0|0|7|4|0|
| Protocol mock / 39b721b16016 |0|0|7|4|0|
| Web / cbfccac71961 |0|0|4|0|0|
| RabbitMQ4.2.9 / 1427f0740d94 |0|0|7|4|0|

Together with the unchanged API/worker scan results, the candidate fleet has zero critical/high, **67 medium,28 low and1 unknown** occurrences. This is not zero-CVE security clearance. Initial critical/high findings were remediated in actual artifact contents, without severity filters, ignored-unfixed flags, advisory suppression, checksum/age/TLS bypass or fabricated metadata. Patched candidate IDs/config/platform manifests are in the ignored per-candidate scan records.

Root's secure PostgreSQL candidate uses the pinned major17.12 base; gosu1.20 is rebuilt with Go1.27.4 and readonly module resolution; the trusted signed libxml2r3 APK is installed with no network after an explicit x86_64 check. Both Python runtime images remove unused pip/ensurepip installer code; the build stage retains dependency installation and all ten actual application pins remain. The protocol runtime is Alpine with verified native wheels and the pure-Python FTP source distribution. Root owns actual real-transport, initialization, fresh-stack and restart/state preservation acceptance; those remain separate gates.

The reviewer checked four nonempty upstream license files in the actual secure PostgreSQL image as a nonroot read-only/network-disabled process: gosu and moby/sys/user Apache-2.0; Go and x/sys BSD-style notices. SHA-256 evidence is `phase5-gosu-notices-verify.log`. These are image-component obligations, not a new IntegrationHub source-license selection. A fresh seven-running-image digest/config recheck after final deployment is required before transferring candidate results to the deployed fleet.


## Final deployed-image verification

After operations explicitly acknowledged the completed safe rollout and subsequent restart/persistence checks, `python scripts/security-phase5-final-images.py` ran read-only. All seven live containers were healthy and their runnable OCI platform manifests exactly matched the reviewed scanner records; report ImageID config digests agreed as well. No service was restarted, authenticated to, modified or recreated by this security check. The trusted DB metadata remained fresh/unexpired.

The deployed fleet therefore inherits the completed exact-image scans: **0 critical,0 high,67 medium,28 low,1 unknown** occurrences in the checked advisory database. This replaces the initial baseline's critical/high FAIL, without erasing that evidence. It is not zero-CVE, full exploitability clearance, production certification or permission to publish. Runtime transport/persistence acceptance remains operations/QA evidence; final publication still requires source-license and author/historical-image privacy decisions.

Evidence: ignored `artifacts/phase5-final-deployed-images.json` records verification time, all exact live/reviewed manifests/configs, individual severity counts and DB integrity/freshness identifiers. It is reproducible with `python scripts/security-phase5-final-images.py` while the exact reviewed images/verified cache artifacts are retained. Any changed deployed platform/config requires a new completed scan before that image can inherit these findings.


Publication refresh after frontend staging:393 exact index files/67 PNGs and21 commits/680 historical blobs were checked in separate index/current/history scopes; no selected private prefix, suspicious filename, >1 MiB file or PNG metadata identity flag was reported. These bounded findings do not clear historical raster identifiers, Git author attribution or ignored local operational credential logs. Root's shared security audit owns the latter risk gate. Final index changes require another scan; this agent made no Git/index mutation or commit.
