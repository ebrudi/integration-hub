# Phase II security and dependency evidence

Reviewed 2026-11-26 against the local working tree. This is a bounded source, package and local-runtime review, not a penetration test, exhaustive secret scan, production certification or legal opinion. No push, publication, external service activation, project-license decision, history rewrite or credential rotation occurred.

## Executed checks

| Check | Actual result and evidence |
|---|---|
| Whole NuGet graph | `dotnet list IntegrationHub.slnx package --vulnerable --include-transitive --format json --no-restore`: seven projects, zero reported vulnerable package entries. Ignored evidence: `artifacts/phase2-whole-nuget-audit.json` (PowerShell 5 UTF-16 output). This is advisory-feed coverage of the restored graph, not proof that dependencies have no vulnerabilities. |
| Bounded private-credential patterns | Scanned 188 tracked/untracked nonignored current files and every tracked file in all seven existing commits for AWS access-key IDs, GitHub token prefixes, OpenAI-style token prefixes and private-key headers. Zero matching filenames/commit-filename pairs. Secret values were not printed. This does not cover every credential format, ignored files, external systems or arbitrary binary encodings. |
| Isolated Production security HTTP check | `node scripts/production-security-check.mjs`: nine checks passed against the current local API image and a task-owned PostgreSQL 17.9 container. Evidence: `artifacts/phase2-production-security.log`. All task-owned API/database containers and their temporary anonymous volumes were removed; the six main services and persistent volumes were preserved. |
| Database/security helpers | Three selected tests passed: Production demo/token revocation helpers, additive administration upgrade with existing account/partner preservation, and separate workflow/Hub migration histories. Evidence: `artifacts/phase2-administration-tests/administration.trx`. |
| Durable broker processing | Final RabbitMQ 4.2.5/PostgreSQL 17.9 Testcontainers scenario passed, including real broker outage, duplicate suppression, 10/20-second TTL retries, three-attempt DLQ, operator reprocessing and broker restart persistence. Evidence: `artifacts/phase2-messaging-tests/messaging-final.trx`. |

The runtime Production check seeded four demo users with a random password in an isolated Development database, explicitly created a separate non-demo owner, then reused only that temporary database in Production. Production rejected demo login, accepted the owner, created no extra users, rejected the owner's Development-signed JWT, rejected a demo JWT even when signed with the valid temporary Production key, and exited nonzero when configured with the public Development signing key. Random passwords/keys were kept out of output and checked-in artifacts. Initial Node 20 runs ended with unsettled top-level-await exit 13; an explicit lifetime timer corrected the harness, its exact orphan task containers were removed, and the final nine-check run passed.

Root separately reported 35 Phase II HTTP smoke checks passing, including actual three-attempt DLQ/reprocessing, roles/JWT revocation, audited raw payload access, six-node workflow execution and EDI. That broader smoke run is root evidence; it was not rerun or inferred by this review.

## Public synthetic defaults and account controls

The public synthetic demo password, database/broker defaults and Development signing key remain intentionally visible in project examples/Compose and existing Git history. Root's history review identified the demo string in four existing commits. Zero private-pattern matches must not be described as an absence of all credentials or all secret-like strings. History was not rewritten.

The additive administration migration marks the four existing seeded usernames as Development demo identities. Newly seeded Development users carry the same marker. Production login and per-request JWT validation reject these identities even when the same Development database is retained. Startup rejects the known `development-only-` signing-key prefix outside Development. These checks do not establish the entropy or custody of an arbitrary replacement signing key.

PBKDF2-SHA256 retains random 16-byte salts, 210,000 iterations and fixed-time comparison. Admin creation/reset requires 16–256-character passwords and bounded ASCII usernames, with no new production password default. Admin responses omit password hashes and security versions. Role/active changes and password reset increment a security version; every authenticated request checks the current database account, active flag, role and version. Tokens lacking the version claim are rejected. Client logout still clears the client token; it does not itself increment that database version, so an otherwise current stolen token can remain valid until expiry or an administrator security change.

Administrator membership updates use a transaction-scoped advisory lock, current-actor recheck and row lock. Self-demotion/deactivation is blocked, and an active usable administrator must remain; Production does not count blocked demo accounts as usable administrators. Mutations write audit records without password material. Initial Production owner provisioning remains an explicit deployment operation, not a public default or an unauthenticated bootstrap endpoint.

## Workflow, payload and transport review

Workflow definitions are limited to 64,000 serialized characters, 32 nodes and 64 edges; IDs/configuration are bounded, cycles and unsupported configuration keys are rejected. Execution has four process-local slots, a 20-second budget, 128 steps, at most 100 values per node, 2 MB per-node data and 8 MB cumulative output. These are local safeguards, not cluster-wide admission control or measured capacity guarantees.

The runtime accepts only the `local-erp-orders` and `local-erp-health` profiles. Graphs cannot supply arbitrary URLs or credentials. The configured destination must use the local ERP/loopback host allowlist and `/orders`; only GET/POST are permitted, redirects are disabled, requests have timeouts, and streamed responses stop above 2 MB even without a Content-Length header. This constrains user-controlled SSRF in the local demo. It does not implement a general secure connector platform, DNS/IP pinning, production destination authorization or TLS transport.

Message summaries omit payloads; role-aware detail applies bounded masking, while raw reveal requires Write authorization and an audit record. Workflow node snapshots are bounded and masked. Masking is heuristic and does not classify all possible personal data or secrets; raw source messages remain in PostgreSQL. Retention, encryption/access review, audit retention and production data classification remain deployment work. The earlier `docs/security/PHASE_II_REVIEW.md` statements that user management/revocation are absent describe an earlier checkpoint and are superseded here.

The outbox stores dispatch identity/correlation, not duplicate payload bodies. Message state and retry/DLQ outbox records commit together before ACK. Confirmed mandatory persistent publication targets durable quorum queues; retry DLX uses at-least-once transfer and reject-publish overflow. Application processing is bounded to three attempts. Infrastructure NACK/reconnection uses five-second backoff and does not consume that budget; the processing queue disables the broker's separate poison-delivery limit to preserve Pending recovery through database outages. Reprocessing creates a new generation; old deliveries cannot advance it. Broker DLQ envelopes remain historical evidence after operator recovery, so queue depth and current DB dead-letter count have different meanings. Exactly-once external business effects still depend on a durable recipient idempotency ledger; the mock's ledger is process-local.

## New package license inventory

| Package | Resolved version | Cached nuspec declaration | Provenance |
|---|---|---|---|
| RabbitMQ.Client | 7.3.0, direct | `Apache-2.0 OR MPL-2.0`; Broadcom, copyright 2007–2026 | `.cache/nuget-seed/rabbitmq.client/7.3.0/rabbitmq.client.nuspec`; upstream git commit `04db999754ef756a370a63633dee2a75bd44d882` |
| System.Threading.RateLimiting | 8.0.0, transitive | MIT; Microsoft | `.cache/nuget-seed/system.threading.ratelimiting/8.0.0/system.threading.ratelimiting.nuspec` |

The restored .NET 10 graph resolves RabbitMQ.Client's net8.0 asset (the package supplies net8.0/netstandard2.0 assets; .NET 10 consumes net8.0) with System.Threading.RateLimiting as its added package dependency. Direct versions and resolved dependency lockfiles are pinned. The upstream [RabbitMQ .NET client overview](https://www.rabbitmq.com/client-libraries/dotnet) documents the supported 7.x series and dual licensing; its [API guide](https://www.rabbitmq.com/client-libraries/dotnet-api-guide) and [publisher-confirm tutorial](https://www.rabbitmq.com/tutorials/tutorial-seven-dotnet) informed the confirmed-publish implementation. Package declarations identify obligations; they are not a license grant for IntegrationHub or a completed legal determination. The owner's source-license decision remains pending. Preserve dependency notices and applicable license texts in a release; root owns the aggregate THIRD_PARTY_NOTICES/inventory update.

## Remaining release gates

- Obtain owner approval for the project license, repository visibility and any publication/push/release.
- Provision private deployment secrets and a non-demo initial owner; review retained databases and remove reliance on public local defaults. Changing an environment demo password does not rotate existing password hashes.
- Supply production TLS, broker/vhost isolation, backups/restore, recipient idempotency, retention and operational monitoring. Local plain AMQP/HTTP is not production transport assurance.
- Run container OS vulnerability scanning, production load/availability testing and remote CI before claiming those results. The NuGet advisory scan does not cover OS images or npm packages.
- Keep EDI claims limited to the implemented bounded synthetic profiles; no standards/partner certification is established. Static template review found brands/format identifiers and an English document title; dynamic server errors/statuses and full accessibility/localization need their own acceptance scope.

No production readiness or public-release certification is claimed.
