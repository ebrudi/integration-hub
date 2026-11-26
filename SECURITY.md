Current Phase IV evidence: [security audit](docs/SECURITY_AUDIT.md), [release gates](docs/RELEASE_READINESS.md), [scanner details](docs/phase-iv/SECURITY_SCAN.md). OS image advisory refresh is blocked; no clearance is claimed.

# Security policy

Current local beta evidence: [independent Phase III review](docs/phase-iii/SECURITY_REVIEW.md), [actual tests](docs/TEST_REPORT.md), [blocked OS image scan](docs/phase-iii/IMAGE_SCAN.md). Protocol credentials use AES-GCM and a separate protected local key volume; this is not production KMS. SFTP host verification is mandatory. Public synthetic demo defaults remain in history; production rejects demo identities and known public signing defaults. Do not reuse local defaults for production.

This is a portfolio development project, not a production-certified integration gateway. Report vulnerabilities privately to the repository owner through GitHub private vulnerability reporting when enabled; do not include secrets or customer payloads in public issues.

Development credentials are for local Development containers only. Do not expose the demo stack publicly. Production requires independent keys, a managed secret store, TLS termination, backups, monitoring and an operational security review. See docs/security for the concrete implementation review and limitations.

The application must reject unsafe XML, bound payload processing and enforce roles at API endpoints. Connector destinations must be explicitly allowlisted. Never execute user mapping expressions as code. Run dependency audits before release; build success alone does not demonstrate vulnerability absence.
