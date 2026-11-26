# Container image vulnerability scan: blocked, not passed

2026-11-26. Package advisory checks passed separately; they do not establish OS image safety.

Root attempted a local API-image archive scan using pinned Grype0.121.3 (`anchore/grype:v0.121.3`, image digest `sha256:13113eeceab017260370cf540e1d25442c59665fd07d1b09b66d63bb0c282887`). The scanner had one CPU and768MiB memory. The image archive stayed local; no application image or SBOM was uploaded. Public vulnerability database download was required. Version provenance: [official release](https://github.com/anchore/grype/releases/tag/v0.121.3); archive target behavior: [official scan-target guide](https://oss.anchore.com/docs/guides/vulnerability/scan-targets/).

The first Windows-bind database initialization made slow progress, expanding a multi-gigabyte public database. Root stopped only its verified task-owned scanner and retried with project-owned native Linux cache volume `integrationhub_scan_cache_phase3`. The retry failed after507seconds:

```text
WARN error updating db: unable to download db: unexpected EOF
ERROR failed to load vulnerability db: database does not exist
```

Evidence: local ignored `artifacts/phase3-image-scan.log` and `artifacts/phase3-image-scan-linuxcache.log`. `artifacts/scanner-results/api-cves.json` is empty and is not a finding report. Both task scanner containers stopped/removed; application services and volumes were preserved. No TLS verification, database validation or security threshold was disabled. Do not report zero CVEs or a passed image scan.

An attempted cleanup of root's generated partial public database folder `artifacts/grype-db/grype-db-download3440044451` was rejected by automatic approval policy. It remains locally (~3.6GB), ignored by Git. No alternative deletion path was attempted. The native scan-cache volume is project-labelled and contains only public scanner cache, not application credentials.

Before publication, retry with a complete validated advisory database and scan all seven service images, review actual severity/fixability and refresh pinned images where appropriate. Container OS vulnerability assessment remains an open release gate; this is an external database initialization blocker, not a passing result or a reason to weaken security controls.
