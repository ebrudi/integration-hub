# Phase V security audit

Updated 2026-11-27. Actual independent child agent phase4_security reviewed other agents' work; root and operations cross-reviewed boundaries. Bounded local assessment, not penetration-test certification.

| Check | Status | Evidence / boundary |
|---|---|---|
| Trusted DB integrity/freshness | PASS | Official schema-2 OCI layer SHA256 and extracted DB rehash; no TLS/hash/age bypass |
| Original seven images | FAIL | 18 Critical / 298 High occurrences; 12 unique Critical / 125 unique High IDs |
| Final seven running images | PASS | Exact live platform/config matches reviewed scans; zero Critical/High, 67 Medium, 28 Low, one Unknown |
| NuGet/npm/exact Python feeds | PASS | Current checked feeds report zero; 87 NuGet/103 npm/10 Python catalog entries |
| Workflow monitoring access/dispatch | PASS | Payload masking, Viewer denial, idempotent terminal updates and legacy dispatch/replay guards |
| Known secret/key/file publication scan | PASS | Bounded source/history patterns; final index refresh required |
| Universal PII/proprietary absence | NOT TESTED | Patterns cannot certify every datum or code provenance |
| Git author privacy | BLOCKED | One non-noreply identity, withheld pending owner decision |
| Historical screenshot business metadata | BLOCKED | Owner-supplied mapping label may exist in old PNGs; new public captures use isolated synthetic fixtures |
| Stopped local backup-helper logs | BLOCKED | Possible raw broker archive log copy; encrypted backup exists; cleanup awaits owner approval |
| Production KMS/rotation/HA/offsite DR | NOT TESTED | No production infrastructure or paid service created |

The official compressed DB layer is 145422682 bytes, SHA256 d4596e8a5cfcaedee3741d685ceb916fc761d67be53981771e6e28b35d3be87b. Metadata update: 2026-11-26T19:04:08Z. Scanner digest, raw DB digest, official sources, exact image identities and findings: [phase-v security](phase-v/SECURITY.md). Scans run offline, bounded CPU/RAM, non-root, read-only inputs, without a Docker socket or ignore rules.

Remediation uses PostgreSQL17.12, Nginx1.30.8, Python3.13.18 and RabbitMQ4.2.9. Gosu1.20 is rebuilt with pinned Go1.27.4; official same-branch libxml2 APK is SHA256-checked and signature-verified by Alpine keys. Unused pip/ensurepip installers are removed from new Python runtime images; application dependencies remain. This is runtime minimization, not scanner exclusion. Four helper component licenses are preserved in THIRD_PARTY_NOTICES. PostgreSQL is amd64-specific; RabbitMQ4.2 community support has ended. Residual Medium/Low/Unknown findings and advisory freshness require continued review.

Public Development password/signing/database/broker defaults are synthetic and already historical. Production rejects demo identities/public signing defaults and creates no default administrator. Generated keys/credentials, .env, encrypted backups, databases, scanner archives and raw browser artifacts remain ignored. A future reusable real secret requires revocation/rotation first and a separately authorized history-cleaning plan. No automatic history rewrite or global identity change occurred.

For future commits prefer the exact GitHub-provided noreply identity from account settings, configured repository-locally after owner confirmation; never guess a numeric prefix or rewrite old attribution. Owner test captures remain ignored; new public captures use synthetic fixtures. Historical screenshot metadata remains an explicit review gate.

The old 3648778240-byte Grype scratch remains ignored and untouched; prior cleanup rejection was respected. New verified DB artifacts are also ignored. During the state-preserving broker backup, a task-owned helper initially used Docker's default logging driver, so raw archive output may remain in its stopped container log. Main volumes remain unchanged, and authenticated encrypted copies exist. Future helper runs use log-driver none. Existing helper logs are not removed without owner approval and must not be published.

No public repository, push, final source license, paid service or other-project change was performed. Full broker restore remains NOT TESTED; the existing isolated PostgreSQL/protocol restore is a narrower tested scope.
