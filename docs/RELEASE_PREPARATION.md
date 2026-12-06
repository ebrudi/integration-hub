# Release preparation

Target ebrudi/integration-hub, proposed v0.1.0-beta. Apache-2.0 is selected and recorded in the root LICENSE. Publication remains gated on final security, test and packaging checks.

The reviewable package includes English/Turkish READMEs, actual synthetic PNGs, architecture/ADRs/Mermaid, six local demos, the saved-mapping journey, API examples, security/troubleshooting/contribution guides, changelog, exact dependency notices and SHA-pinned GitHub Actions. Generated credentials, backup archives, databases, scanner DBs and traces stay ignored.

Phase V local source milestones include 5199a66 for actual workflow monitoring and f766273 for saved-version feedback/catalogs/drafts and 23-case browser proof. Subsequent hardening/operations/docs hashes are recorded in actual git log; no future hash or fake history is invented. Full regression/failures: [TEST_REPORT](TEST_REPORT.md).

Exact seven deployed images now match reviewed scans with zero Critical/High; remaining findings and support limitations remain documented. Owner-approved Git author privacy cleanup and publication scope are part of this release preparation. Historical screenshot business metadata, local task-helper log cleanup and hosted CI remain separate release gates.

[Release draft](phase-v/RELEASE_NOTES.md), [user journey](phase-v/USER_JOURNEY.md), [release gates](RELEASE_READINESS.md) and [publish checklist](GITHUB_PUBLISH_CHECKLIST.md) provide the concrete review package. Apache-2.0 is recommended for its explicit patent terms; dependencies retain their own obligations. Hosted CI has not run and no success badge is claimed.

Description: B2B integration workspace with .NET10, Angular, visual workflows, safe mapping, RabbitMQ outbox and scoped EDI inspection.

Topics: b2b-integration, dotnet, angular, postgresql, rabbitmq, data-mapping, middleware, docker-compose, clean-architecture.

A local beta is not production certification. Full broker restore, independent clean-machine install, HA/KMS/rotation/public TLS/offsite DR and representative sustained capacity remain outside the verified scope.
