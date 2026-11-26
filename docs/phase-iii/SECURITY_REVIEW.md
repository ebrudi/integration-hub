# Phase III independent security review

Reviewed 2026-11-26 by `phase3_edi_xml` against code owned by the protocol and root/operations agents. The EDI/XML implementation itself was authored by this reviewing agent, so its unit tests are implementation evidence, not an independent audit. This is a bounded source/history review with targeted findings, not a penetration test, exhaustive secret scan, container OS CVE assessment or production certification.

## Findings sent to owners

| Finding | Risk and correction | Review status |
|---|---|---|
| Scheduler lease could expire before execution after slow DB claim/run insertion | Root moved lease timing after row acquisition, checks at least 30s remaining before bounded 20s execution, and fences completion by the exact claimed lease so an older run cannot clear a newer lease | Corrected source inspected; final root tests remain authoritative |
| XSD accepted regex/assertion facets and arbitrary occurrence counts | Root rejects pattern/assert/assertion, external references, nonnumeric/unbounded or >1000 occurrence values, and bounds depth/nodes/definition/payload | Corrected source inspected; final regression includes rejection tests |
| SSH.NET GetAttributes canonicalizes before LSTAT | A symlink can disappear into its REALPATH target before the attribute check. Protocol owner added bounded directory-entry inspection before canonicalization; local mock separately rejects symlinks | Corrected source inspected; generic hostile-server TOCTOU safety is not claimed |
| WSDL inspection bypassed connector concurrency slots | Protocol owner now shares the four-operation admission semaphore, five-second timeout, bounded response and release-in-finally path; capacity returns429 | Corrected source inspected |
| HTTP echo/SOAP can embed sensitive JSON as string content | Root added bounded recursive inspection of structured JSON string values and XML leaf text, preserving benign values and redacting at embedded-depth cap. Escaped JSON key handling remains parser-first | Corrected source inspected; five new root regression cases, final combined result reported separately |
| Runtime credential source initially used plaintext volume files | Protocol owner added AES-256-GCM envelopes, a separately mounted random master key, slot-name authenticated data, capped reads and buffer clearing. No credential column or general user-secret registry was added | Corrected source inspected; wrong-key/authentication/interop tests belong to protocol/root reports |

The SSH.NET behavior was checked against the exact pinned [2026.0.1 SftpClient source](https://github.com/sshnet/SSH.NET/blob/2026.0.1/src/Renci.SshNet/SftpClient.cs) and [SftpSession source](https://github.com/sshnet/SSH.NET/blob/2026.0.1/src/Renci.SshNet/Sftp/SftpSession.cs): GetAttributes resolves a canonical path; canonicalization performs REALPATH. No copyrighted source was copied into the project.

## Controls observed

- HTTP/SOAP profiles have fixed server-controlled local destinations, no user URLs, no redirects/cookies/proxy, bounded header/query allowlists and URL-encoded query values. Users cannot inject Host/Authorization or overwrite the runtime auth token.
- FTP supports only passive EPSV transfers to the authenticated control peer's IP; server-supplied hosts are not followed. Commands reject controls, filenames reject directories/traversal, and transfer/list sizes are capped. FTP remains plaintext and explicitly warned; only synthetic isolated mock traffic is supported.
- SFTP has strict SHA256 host-key comparison, password and private-key authentication, bounded timeout/list/file limits and no insecure trust callback. The mock enables no shell, exec or forwarding and confines files to its own Docker volume.
- Credential envelopes contain a random12-byte nonce and16-byte authentication tag, use slot names as authenticated data, and have bounded size. The separate32-byte master key and encrypted volumes are readable only to the configured runtime owner/group. API mounts them read-only; web/worker do not receive them. Keys are not generated into repository files or stored in PostgreSQL. Authenticated encryption does not protect an already compromised API process or Docker administrator.
- Scheduler endpoints enforce Write/Operate policies. Listing omits saved payloads. Runs use the real workflow engine, its shared four-run concurrency limit and masked history. Row locking/lease fencing protect the declared local execution budget; missed periods coalesce rather than creating unbounded catch-up runs.
- Schema definitions reject external XSD include/import/redefine, DTDs/entities/network resolvers; JSON schemas reject unsupported keywords such as remote references. Source/definition/validation work caps exist. Rich schemas still need production CPU/load assessment; no process-isolated validator guarantee is claimed.
- Batch replay requires Operate, at most20 distinct IDs, per-message state/generation checks and audit events. Retention settings are Admin-only and preview-only; this work does not delete retained messages or volumes.
- Existing JWT signature/issuer/audience/expiry plus database active/role/security-version checks remain; changing password/role/status invalidates subsequent requests. Demo identities and public signing defaults are rejected outside Development. PBKDF2 hashing parameters and audited raw-reveal role restrictions were not weakened.
- EF/interpolated SQL uses parameterized values; user-controlled identifiers are not concatenated into SQL. Angular interpolation is escaped; no new arbitrary expression/code execution is introduced. Default logs contain statuses/types, not payloads, keys or decrypted credentials.
- Application/mocks are nonroot with read-only roots, dropped capabilities, no-new-privileges and loopback-only public API/web. Protocol ports/volumes stay internal. Root's runtime inspection, package audit and security tests provide final deployment evidence.

## Executed bounded private-pattern scan

The scan read current tracked/untracked nonignored nonimage files and all tracked nonimage blobs in the ten existing commits. It searched AWS access-key prefixes, common GitHub token prefixes, OpenAI-style project token prefixes and RSA/EC/OpenSSH/private-key PEM headers. Only counts and matching filenames would be printed; secret values were not output.

| Scope | Actual result |
|---|---:|
| Current nonimage files at scan checkpoint |238 |
| Current matching files |0 |
| Git commits inspected |10 |
| Historical tracked file versions inspected |1068 |
| Historical matching file/version pairs |0 |
| Commits containing the known public synthetic demo-password string |9 |

Local ignored evidence: `artifacts/phase3-security-scan.json`. This is not proof of absence of unknown credentials, arbitrary encodings, binary/image contents, ignored files or external secrets. Public synthetic Development password, database/broker defaults and signing key deliberately remain in examples and history; do not describe zero private-pattern matches as credential absence. No history rewrite or credential rotation was performed. New protocol credentials are random runtime-only synthetic credentials; production reuse is unsupported.

## Remaining release gates

Keep the stack local. Production requires private key/secret custody and rotation, initial non-demo owner provisioning, TLS and transport policies, durable recipient idempotency, backup/restore, audit/payload retention, OS image/advisory review, load/availability evidence and operational monitoring. A separate application master-key volume is a local development envelope store, not a managed HSM/vault or complete enterprise credential lifecycle. Key-based payload inspection is not general PII/DLP detection. The mock's private-key auth and host pin must pass actual integration tests before being called verified.

Owner approval is still required for final source license, repository visibility/creation, public push and release. No publication, paid/external service activation, global change or other-project modification occurred in this review.
