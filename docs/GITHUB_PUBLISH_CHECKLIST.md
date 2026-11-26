# GitHub publish checklist

Target: ebrudi/integration-hub, proposed v0.1.0-beta. **HOLD. No repository, push, public tag/release or final source license was created.**

| Criterion | Status | Required action |
|---|---|---|
| Local implementation/build/browser evidence | PASS | Review TEST_REPORT and actual local commits |
| Exact seven deployed OS image assessment | PASS | Zero Critical/High; retain residual findings and scan freshness |
| Current source/history pattern inventory | PASS | Refresh final index, inspect artifacts and screenshot provenance |
| Historical owner mapping labels | BLOCKED | Owner reviews business metadata in old PNGs/history; no automatic rewrite |
| Git author disclosure/privacy | BLOCKED | Owner approves attribution or a separately authorized cleanup plan |
| Local stopped backup-helper log confidentiality | BLOCKED | Owner-approved narrowly scoped cleanup/review; no public archive |
| Final source license | BLOCKED | Owner chooses Apache-2.0 or MIT |
| Third-party obligations | PASS | Preserve runtime helper and other notices, including mock dependencies |
| README/demo/API/release draft | PASS | Local documented scope; inspect final screenshots |
| Hosted CI | NOT TESTED | Observe exact pushed revision after authorized push; no success badge |
| Repository creation/visibility | BLOCKED | Explicit owner approval |
| Push/tag/release | BLOCKED | Explicit owner approval |
| Generated files excluded | PASS | Local .env, keys, backups, DBs, traces and scanner data ignored |

Description: B2B integration workspace with .NET 10, Angular, visual workflows, safe mapping, RabbitMQ outbox and scoped EDI inspection.

Topics: b2b-integration, dotnet, angular, postgresql, rabbitmq, data-mapping, middleware, docker-compose, clean-architecture.

Apache-2.0 is recommended for its explicit patent grant and contributor terms. MIT is shorter, permissive and simpler but lacks Apache's explicit patent provisions. Neither overrides dependencies' licenses. See [comparison](phase-iv/LICENSE_REVIEW.md), [current license/privacy review](phase-v/LICENSE_PRIVACY.md) and [notices](../THIRD_PARTY_NOTICES.md). No final source license is selected.

Use the account's actual GitHub noreply email for future commits only after owner confirmation; do not guess its numeric ID, change global settings or rewrite history. Review exact staged contents/history/images and specify license, visibility and push/release scope before any external write.
