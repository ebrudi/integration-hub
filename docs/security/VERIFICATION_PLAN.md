# Security verification plan

This is a verification plan, not an assurance statement. Findings and actual results belong in docs/TEST_REPORT.md and docs/KNOWN_ISSUES.md. No security check below is marked passed by this document.

| Boundary | Required behavior | Negative verification |
|---|---|---|
| Authentication | Hashed passwords, strong environment JWT key, validated issuer/audience/signature/expiry; demo identities development only | Invalid password, expired/foreign token, production demo identity denial |
| Authorization | Per-operation role policy on backend; least privilege | Viewer POST/retry/save denied; Operator definition changes denied |
| XML | DTD prohibited, resolver null, entity and document size bounds | External entity and billion-laughs fixtures rejected without network or file read |
| JSON/CSV/mapping | Request/body/depth/row/field/rule limits; fixed rule allowlist, no eval, invariant decimal parsing | Deep object, huge record, unknown rule, invalid numeric/date input controlled failures |
| Database | Parameterized EF queries, uniqueness and atomic idempotency; version concurrency | SQL-like search remains data; concurrent duplicate submissions produce one accepted job |
| UI | Angular escaped interpolation; no raw payload HTML injection; CSP review | Payload containing script appears as text; no bearer token in URL or logging |
| CSRF/CORS | Bearer authorization explicitly attached, no ambient auth cookie; exact allowed origins | Untrusted origin preflight denied; unauthenticated mutation fails |
| Outbound HTTP | Fixed demo ERP target or strict allowlist; bounded timeout/redirects/body, no arbitrary URLs | Loopback/metadata/private-address bypass attempts denied for user supplied destinations |
| Credentials | Environment secret injection, encrypted persistent connection secrets, git ignored .env | Missing signing key fails closed; no plaintext connection secrets in API responses or logs |
| Retry/broker | Bounded retry, backoff, DLQ, durable acknowledgement and idempotency | Worker restart and duplicate delivery do not duplicate ERP side effects |
| Audit/logging | Actor, action, object and UTC timestamp; no password/JWT/full payload logging; restricted read access | Secret-bearing request does not expose token/password in logs |
| Containers | Loopback published ports, least privilege, health checks, pinned versions | Exposed bindings inspected; no Docker socket mounted into app |
| Dependencies | Restore lockfiles, vulnerability audit and license inventory | Record tool/date/results, do not equate successful restore with clean audit |

## Scope cautions

Local HTTP is acceptable for isolated demo use; production requires TLS, managed secrets, proper identity lifecycle, retention, backup and recovery validation. These are release limitations to document, not reasons to disable validation. No real customer payloads should enter this demo.

## Reference guidance

- OWASP [SSRF prevention](https://cheatsheetseries.owasp.org/cheatsheets/Server_Side_Request_Forgery_Prevention_Cheat_Sheet.html)
- OWASP [XML external entity prevention](https://cheatsheetseries.owasp.org/cheatsheets/XML_External_Entity_Prevention_Cheat_Sheet.html)
- Microsoft [ASP.NET Core authorization](https://learn.microsoft.com/aspnet/core/security/authorization/introduction)
