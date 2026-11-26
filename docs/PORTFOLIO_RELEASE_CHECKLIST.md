# Portfolio release checklist

This file prepares a reviewable release. It does not authorize repository creation, push, public publishing or a final license choice. Check boxes only against observed evidence.

## Before requesting owner approval

- [ ] Record final backend/frontend build, unit, integration, smoke and browser E2E commands/results in TEST_REPORT; link any failures.
- [ ] Verify fresh Docker Compose startup, service health, loopback bindings and persistence after restart; document data-reset behavior of ERP mock.
- [ ] Verify no secrets, real customer records, generated JWTs, .env, logs or browser traces containing credentials are tracked.
- [ ] Confirm latest dependency vulnerability audits, direct/transitive license inventory and remaining advisories; preserve third-party notices.
- [ ] Capture real screenshots from the working application and visually inspect login, dashboard, message detail and mapping preview. Add README image links only after files exist.
- [ ] Keep limitations explicit: RabbitMQ transport/DLQ, EDI parser, workflows, protocol adapters and identity lifecycle must not be advertised as shipping if deferred.
- [ ] Review English/Turkish README installation instructions against a clean checkout and ensure links resolve.
- [ ] Record local commit IDs, proposed repository description/topics and changelog for the actual delivered snapshot.

## Concrete owner decisions

- [ ] Approve final project license after reviewing [proposal](product/LICENSE_PROPOSAL.md) and [dependency inventory](product/DEPENDENCY_LICENSES.md).
- [ ] Approve creating repository `ebrudi/integration-hub`, including chosen visibility and contents.
- [ ] Approve pushing the reviewed local commits to the selected remote.
- [ ] Approve a public release/tag separately if requested; no external paid service is needed.

Suggested repository description: **B2B integration workspace with .NET10, Angular, safe XML/JSON/CSV transformations, visual mapping and message observability.**

Suggested topics: `dotnet`, `angular`, `b2b-integration`, `data-transformation`, `postgresql`, `docker-compose`, `clean-architecture`.

No repository was created or published by this checklist. No CI badge should claim passing until the actual hosted workflow has run successfully.
