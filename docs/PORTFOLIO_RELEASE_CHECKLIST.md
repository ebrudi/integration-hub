# Portfolio release checklist

This file prepares a reviewable release. It does not authorize repository creation, push, public publishing or a final license choice. Check boxes only against observed evidence.

## Before requesting owner approval

- [x] Record final backend/frontend build, unit, integration, smoke and browser E2E commands/results in TEST_REPORT, including corrected failures.
- [x] Verify current-stack Docker rebuild/startup, service health, loopback bindings and persistence after restart; document ERP mock's process-local receipt behavior. A clean-machine installation remains untested.
- [ ] Verify no secrets, real customer records, generated JWTs, .env, logs or browser traces containing credentials are tracked.
- [x] Confirm current package audits and dependency/license inventory; preserve notices. OS image CVE assessment remains open.
- [x] Capture and inspect 28 real application screenshots; README links reference existing files.
- [x] Keep exact sixteen-node/fourteen-rule/eight-profile EDI/protocol/scheduler/schema scope and deferred production work explicit.
- [ ] Resolve blocked OS image advisory DB initialization and review actual image findings; never treat an empty result as zero CVEs.
- [ ] Review English/Turkish README installation instructions against a clean checkout and ensure links resolve.
- [x] Record local development stages, proposed repository metadata and actual changelog in RELEASE_PREPARATION.

## Concrete owner decisions

- [ ] Approve final project license after reviewing [proposal](product/LICENSE_PROPOSAL.md) and [dependency inventory](product/DEPENDENCY_LICENSES.md).
- [ ] Approve creating repository `ebrudi/integration-hub`, including chosen visibility and contents.
- [ ] Approve pushing the reviewed local commits to the selected remote.
- [ ] Approve a public release/tag separately if requested; no external paid service is needed.

Suggested repository description: **B2B integration workspace with .NET10, Angular, safe XML/JSON/CSV transformations, visual mapping and message observability.**

Suggested topics: `dotnet`, `angular`, `b2b-integration`, `data-transformation`, `postgresql`, `docker-compose`, `clean-architecture`.

No repository was created or published by this checklist. No CI badge should claim passing until the actual hosted workflow has run successfully.
