# GitHub publish checklist

Target: ebrudi/integration-hub, proposed v0.1.0-beta. Apache-2.0 is selected in the root LICENSE; final publication remains gated by this checklist.

| Criterion | Status | Required action |
|---|---|---|
| Local implementation/build/browser evidence | PASS | Review TEST_REPORT and actual local commits |
| Exact seven deployed OS image assessment | PASS | Zero Critical/High; retain residual findings and scan freshness |
| Current source/history pattern inventory | PASS | Refresh final index, inspect artifacts and screenshot provenance |
| Historical owner mapping labels | BLOCKED | Owner reviews business metadata in old PNGs/history; no automatic rewrite |
| Git author disclosure/privacy | IN PROGRESS | Rewrite local author metadata to the owner's GitHub noreply identity before first public push |
| Local stopped backup-helper log confidentiality | BLOCKED | Owner-approved narrowly scoped cleanup/review; no public archive |
| Final source license | PASS | Root LICENSE applies Apache-2.0 to IntegrationHub source |
| Third-party obligations | PASS | Preserve runtime helper and other notices, including mock dependencies |
| README/demo/API/release draft | PASS | Local documented scope; inspect final screenshots |
| Hosted CI | NOT TESTED | Observe exact pushed revision after authorized push; no success badge |
| Repository creation/visibility | PASS | Existing repository is public; do not change visibility |
| Push/tag/release | IN PROGRESS | Push only after final local verification |
| Generated files excluded | PASS | Local .env, keys, backups, DBs, traces and scanner data ignored |

Description: B2B integration workspace with .NET 10, Angular, visual workflows, safe mapping, RabbitMQ outbox and scoped EDI inspection.

Topics: b2b-integration, dotnet, angular, postgresql, rabbitmq, data-mapping, middleware, docker-compose, clean-architecture.

Apache-2.0 is selected for its explicit patent grant and contributor terms. It does not override dependencies' licenses. See [comparison](phase-iv/LICENSE_REVIEW.md), [current license/privacy review](phase-v/LICENSE_PRIVACY.md) and [notices](../THIRD_PARTY_NOTICES.md).

Use the account's GitHub noreply email for the public history. Review exact staged contents/history/images before push; do not change repository visibility.
