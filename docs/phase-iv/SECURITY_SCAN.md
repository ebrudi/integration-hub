# Phase IV dependency, publication and image scan evidence

Date: 2026-11-26. Raw artifacts remain ignored; they are not publication assets. No image, SBOM, source, customer data or secrets were uploaded to a scanning service. Only public package/advisory metadata was requested.

## Completed package checks

- NuGet: `dotnet list IntegrationHub.slnx package --vulnerable --include-transitive --format json --no-restore`; JSON reports no vulnerable package entries across all listed projects. Artifact `phase4-nuget-audit.json`. Feed/cache visibility limits apply; this is not an OS scan.
- npm: pinned Node 22 Docker container, read-only frontend mount, `npm audit --json`; exit 0, all vulnerability severity counts zero. Artifact `phase4-npm-audit.json`.
- Python: initial container/host urllib attempts timed out. A Windows curl alternative resolved the transport problem without certificate bypass: ten exact-version public PyPI JSON responses verified, zero advisory IDs, exit 0, 4.159 seconds. **PASS within this advisory-feed scope**; not an exhaustive OS/native library assessment. Reproduce with `python scripts/security-python-advisories.py`; at most two concurrent requests, ten-second/4 MiB limits each. Ignored artifact: `phase4-python-curl-audit.json`.

## OS scan recovery attempts

Previous Grype advisory download failed with unexpected EOF. An alternative official Trivy release was checked against [upstream releases](https://github.com/aquasecurity/trivy/releases/tag/v0.76.2), and `aquasec/trivy:0.76.2` was pulled with image digest `sha256:8f6bb947dbc528902e11f2f5be52f7b519f6a39d5d148f41166f2040499768fb`.

Each task-owned scanner container uses CPU 1, memory 1 GiB, no application mounts, and project-labelled cache volume `integrationhub_trivy_cache_phase4`. Bounded `image --download-db-only --cache-dir /cache --no-progress` attempts:

| Official advisory repository | Timeout | Result |
|---|---:|---|
| mirror.gcr.io/aquasec/trivy-db:2 | 2 min | Context deadline exceeded |
| ghcr.io/aquasecurity/trivy-db:2 | 3 min | Context deadline exceeded |
| docker.io/aquasec/trivy-db:2 | 2 min | Context deadline exceeded |

Registry TLS checks remained enabled. No complete DB was accepted, so DB hash/freshness/structural validation and seven image vulnerability scans are **BLOCKED**. Download failure is not a successful integrity check. Current seven-image ID inventory was captured in ignored `phase4-image-inventory.json`; zero images are claimed scanned.

Safe continuation: complete one official download, record DB SHA-256 and metadata timestamps, require current update age (48-hour maximum) and nonexpired next-update metadata, then scan exact local image archives with network disabled, offline mode and updates skipped only after this validation. Follow [official air-gap instructions](https://trivy.dev/docs/latest/advanced/air-gap/). OCI digest verification provides transfer integrity; no separate release-signature verification or OS vulnerability clearance is claimed here. Trivy's vulnerability DB uses BoltDB, not SQLite.

## Publication inventory and scratch storage

`python scripts/security-publication.py` checks tracked and historical blobs for selected private-token/key prefixes and suspicious filenames without printing matches. Initial results: 285 files; 14 commits; 450 unique historical blobs; zero matches, suspicious names or >1 MiB files. Separate contextual email review found twelve synthetic example contexts and ten upstream-notice contacts; Git author privacy remains an explicit owner gate. A bounded pattern scan is not proof of arbitrary PII or private-code absence.

`artifacts/grype-db/grype-db-download3440044451/vulnerability.db` exists at **3,648,778,240 bytes** and `git check-ignore` confirms it is excluded. Initial inspection covered metadata only; the additional read-only structural check below still does not authenticate it for scanning. Neither this scratch nor the failed native cache was deleted. Recommendation: owner may separately approve removal of this exact resolved scratch directory after confirming it has no forensic/continuation value; previous cleanup policy rejection was not bypassed. New scanner cache may also contain incomplete downloads. No persistent application volume was touched.

## Additional safe Grype recovery research

The preserved scratch may contain a complete extracted SQLite file despite the failed archive transfer. Root observed a matching file/page size and an embedded build timestamp of 2026-11-26 06:22:34 UTC, schema 6.1.10. Root's read-only SQLite `quick_check(1)` returned `ok` in 62.479 seconds with a 16 MiB cache/90-second budget (`phase4-grype-quick-check.json`). This is structural/age evidence, not upstream authenticity/integrity validation.

The [official current small manifest](https://grype.anchore.io/databases/v6/latest.json) inspected during this audit declares the same build/schema and archive `vulnerability-db_v6.1.10_2026-11-25T17:53:22Z_1795674154.tar.zst`, SHA-256 `2e9c096bc66d4a8b766ee2d228230440ecd34c5d59714fc92a334cb8567da2c2`. This checksum covers the compressed archive, not the extracted `vulnerability.db`; it cannot be compared directly to the raw database.

Pinned [Grype 0.121.3 import metadata source](https://raw.githubusercontent.com/anchore/grype/v0.121.3/grype/db/v6/import_metadata.go) shows that local `import.json` records a newly calculated `xxh64` of the installed database. That is a later local corruption check, not a trusted upstream SHA-256. The [pinned import implementation](https://raw.githubusercontent.com/anchore/grype/v0.121.3/grype/db/v6/installation/curator.go) supports raw `.db` imports, but copies/hydrates the file and generates this metadata itself. Importing an unauthenticated scratch file would not recover the missing archive-integrity evidence. The documented distribution publishes the archive plus manifest; no upstream raw-database digest was established by this bounded research.

Therefore no synthetic import metadata, validation bypass, original-scratch mutation or multi-gigabyte duplicate was created. Recovery remains **BLOCKED** until a complete archive can be checked against its trusted manifest or an independently trusted exact raw-file digest is obtained. A local hash or successful SQLite check alone does not satisfy this gate. The original EOF may have occurred after full file extraction, but that possibility is not accepted as proof.

A strict HTTPS HEAD request confirmed the official compressed archive is 209,800,536 bytes (~200 MiB). A bounded 1 MiB range request returned HTTP 206 in 5.860 seconds at 178,944 bytes/second. Root then authorized one full official transfer with a 180-second/512 MiB maximum and a 64 KiB/s twenty-second low-speed guard, preserving the original scratch. The transfer aborted correctly with curl exit 28 after 27.000 seconds, 741,056 bytes, observed 27,447 bytes/second. No retry loop, import or validation bypass followed. The unique partial archive is ignored and retained; no file was deleted. The expected whole-archive SHA-256 was not accepted or claimed verified. HEAD/range/download evidence and the small partial files are not substitutes for the complete-archive integrity check.
