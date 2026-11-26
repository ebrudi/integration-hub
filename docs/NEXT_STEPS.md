# Next steps

Continue only in C:/Projects/integration-hub. Read AGENTS, PROJECT_STATUS, TEST_REPORT, RELEASE_READINESS, SECURITY_AUDIT and phase-v reports. Preserve all main volumes and existing immutable mapping definitions.

1. Review historical screenshot business metadata and Git author attribution with the owner. Current public screenshots are synthetic; historical blobs may contain the owner-supplied mapping label. No history rewrite is authorized.
2. Obtain narrowly scoped owner approval before removing stopped task-owned broker-backup helper containers/logs. Exact local inventory is ignored under artifacts/phase5. Do not remove application volumes or the previously rejected Grype scratch.
3. Owner selects the final source license, repository visibility and exact reviewed contents, then explicitly authorizes creation/push/tag/release. Apache-2.0 remains a recommendation only. Prefer the actual GitHub-provided noreply identity for future repository-local commits after confirmation.
4. After an authorized push, observe hosted CI on the exact revision. No badge implies an unobserved successful run.
5. Refresh advisory metadata and exact image/feed assessments when evidence ages. Evaluate a separately tested state-preserving RabbitMQ4.3 migration, residual Medium/Low/Unknown findings and additional PostgreSQL architectures.
6. Production owner lifecycle, KMS/rotation/public TLS/HA/offsite recovery and full broker restore need separate rehearsals. Current local backup/TLS/DR examples do not establish RPO/RTO or production readiness.

Use Start.cmd/Test.cmd/E2E.cmd/Status.cmd/Stop.cmd. Frontend uses pinned Docker Node22; no global update. Serialize auth-heavy suites and exclusive persistence/recreation windows. Unsaved workflow drafts are memory-only across SPA workspaces, not durable across reload/sign-out.

For a synthetic fresh final-image workspace use phase5-workspace.mjs create --confirm-final-images; its ignored context holds credentials and random loopback ports. Derive current API bindings after any recreation. Verify ownership/health, run tests sequentially, then use scoped stop; persistent fixtures are retained. Actual owner-journey overrides belong only in process environment and ignored evidence, never public captures. Positive retention and restore tests remain isolated.

Security reproduction: security-phase5-verify-db.py, security-phase5-scan.py, security-phase5-final-images.py, security-phase5-privacy.py and security-phase5-licenses.py. Do not bypass checksum/TLS/freshness, suppress scan findings, rewrite history or delete scratch to force a PASS.
