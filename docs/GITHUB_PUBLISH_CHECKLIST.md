# GitHub publish checklist

Target: ebrudi/integration-hub, proposed v0.1.0-beta. **No repository, remote push, public tag or final license was created.** Use [release gates](RELEASE_READINESS.md) as the authoritative status.

| Criterion | Status | Next action |
|---|---|---|
| Actual local implementation/build/test evidence | PASS | Review TEST_REPORT and exact local commits |
| Current OS image vulnerability assessment | BLOCKED | Complete trusted OS download and assess actual image findings |
| Publication secret/file inventory | PASS | Rerun against final staged files and history; bounded scope only |
| Git author identity disclosure | BLOCKED | Owner approves attribution or separately authorizes a privacy/history plan |
| Final MIT/Apache-2.0 source license | BLOCKED | Owner decides; do not add LICENSE automatically |
| Third-party notices/inventory | PASS | Preserve existing dependency obligations, including local mock LGPL dependencies |
| README/screenshots/demo instructions | PASS | Review actual linked artifacts and documented scope |
| Hosted CI result | NOT TESTED | Observe exact pushed revision only after authorized push |
| Owner repository/visibility approval | BLOCKED | Required before creating a public repository |
| Owner push/release approval | BLOCKED | Required before external writes |
| No generated data/key/archive publication | PASS | Artifacts ignored; check final index again |

Suggested description: B2B integration workspace with .NET10, Angular, bounded visual workflows, safe mapping, RabbitMQ outbox and scoped EDI inspection.

Suggested topics: b2b-integration, dotnet, angular, postgresql, rabbitmq, data-mapping, middleware, docker-compose, clean-architecture.

Apache-2.0 is the recommendation for its explicit patent grant; MIT is shorter and simpler. Neither option overrides third-party notices. See [comparison](phase-iv/LICENSE_REVIEW.md). No unobserved CI success badge is used.

The owner approval must identify license, visibility and reviewed contents. Never rewrite history to hide author metadata/secrets without separate authorization. Do not run public creation/push commands merely because this checklist exists.
