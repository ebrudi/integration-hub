# Phase II source security review

This is an early Phase II source checkpoint retained as review history. Final controls and runtime evidence are in [SECURITY_AND_LICENSES](../phase-ii/SECURITY_AND_LICENSES.md) and [TEST_REPORT](../TEST_REPORT.md). Since this checkpoint, production demo identities are rejected, account security versions revoke subsequent requests, Viewer payload access is denied, masked inspection is default, raw reveal is Write-only and audited, and API/worker/web are nonroot with read-only filesystems/dropped capabilities. The baseline commit count below describes the original seven commits, not current history.

Reviewed 2026-11-26. Scoped source/history inspection and targeted EDI tests; this is not a penetration test, production certification or an exhaustive secret scanner. Only project files were inspected. No history rewrite, credential rotation, external activation, deletion or global setting change was performed.

## Credentials and history

The public synthetic demo password is intentionally present in README, examples, smoke/E2E scripts and Compose. Synthetic database/broker passwords and a Development signing key also appear in Compose/.env.example. `git log --all -S 'IntegrationHub!2026_Local'` identifies existing commits `80a391e` and `c691403`; it would be false to claim these strings are absent from Git history. The repository currently has seven baseline commits. No real cloud/API token, private key or organization credential was identified by the bounded current-tree pattern scan (AWS access-key prefix, GitHub token prefixes, OpenAI-style token prefix and private-key headers). That scan does not prove absence of unknown secrets in all history, binaries or external systems.

These public values are local synthetic credentials. Compose binds API/web to loopback and keeps PostgreSQL/RabbitMQ internal. Development-only seeding is present. Production deployment must use separately provisioned identities and strong secrets, disable Development, and explicitly review any retained demo users/database. Changing an environment demo password does not automatically rotate already seeded user hashes. No deployment or credential change was made here.

## Observed controls

- JWT issuer, audience, lifetime and signing key checks; missing/short signing keys stop startup. PBKDF2-SHA256 uses random salt, 210,000 iterations and fixed-time comparison.
- API route group requires authentication; Write/Operate/Admin policies enforce mutations server-side. Login and API fixed-window rate limits exist. Demo role payload reads remain shared by design.
- Kestrel has a 1,100,000-byte request cap. Existing transformation/XML/JSON/mapping caps remain; EDI has explicit byte/segment/element/component/value caps and serializer expansion checks. EDI accepts only structural JSON and two bounded test profiles, with no executable mapping language or network access.
- XML DTD processing is prohibited, resolver disabled and entity/document bounds configured. EDI XML projection uses XElement escaping and constant element names, rather than parsing or concatenating untrusted markup.
- Frontend source uses escaped Angular interpolation and in-memory bearer tokens. Search found no `innerHTML`, sanitization bypass, eval or Function construction in application source. Nginx defines a same-origin CSP and other defensive headers; inline styles are permitted.
- EF queries parameterize values; row locking uses interpolated SQL with values parameterized. The outbox raw SQL inspected is a constant statement, without user concatenation.
- ERP destination is configuration-only; request payloads cannot set URLs. API/worker disable redirects and set a ten-second timeout. Future configurable connectors still require explicit destination allowlists, DNS/IP validation and secret handling.
- .NET API/worker Dockerfiles pin base-image digests and run as `app`; the ERP service uses read-only filesystem, dropped capabilities and no-new-privileges. Database/broker image tags are version-pinned, without digest pinning at this checkpoint.

## Actionable limits and owner feedback

| Finding | Priority | Action/status |
|---|---|---|
| Public Development defaults exist in working tree/history | Release gate | Preserve honest documentation; provision distinct secrets and identities before any real deployment. No unauthorized history rewrite. |
| Broker consumer JSON envelope previously lacked a body cap | Remediated in source | Messaging owner added a 4,096-byte pre-deserialization bound, JSON depth four and nonnegative generation check. Invalid envelopes reject to the broker DLQ; actual broker integration result belongs to owner/root verification. |
| Broker traffic is plain AMQP inside local Compose | Production gate | Require TLS, isolated credentials/vhosts and broker/network controls before external/production use. |
| JWT logout only clears client token | Known design limit | One-hour bearer tokens remain valid until expiration; no refresh/revocation/user management is claimed. |
| List/dashboard retention and response size | Known scale limit | Summaries, SQL aggregation and retention are needed before production-scale payloads. |
| Dependency/image assurance | Verification limit | Historical clean package results do not cover newly introduced graph changes. Root must rerun locked restore/audits; container OS CVE scanning and remote CI are not implied. |
| EDI semantic validation scope | Explicit product limit | Two synthetic order skeletons only; no certification, complete code lists, partner validation or arbitrary JSON-to-business-EDI generation. |

## Executed EDI verification

`dotnet test tests/IntegrationHub.UnitTests/IntegrationHub.UnitTests.csproj --configuration Release --filter FullyQualifiedName~EdiCodecTests --no-restore` passed 43 tests after adding null/structural JSON guards, envelope scalar checks and repository-fixture tests. An earlier run had one malformed escape test fixture and was corrected; no passing result is inferred from that failed run. Later targeted checks and full integration/browser results are recorded by root in continuation reports. API authentication/403, database/broker recovery and browser acceptance are separate checks, not implied by codec tests.
