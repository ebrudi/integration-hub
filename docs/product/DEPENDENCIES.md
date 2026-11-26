# Technology compatibility and dependency review

Checked against official sources on 2026-11-26. Exact resolved versions must be read from the committed package manifests/lockfiles, not inferred from this design note.

- .NET 10 is LTS, supported through November 2028: [Microsoft lifecycle](https://learn.microsoft.com/en-us/dotnet/core/releases-and-support). Installed SDK reported by the environment audit is 10.0.402. Keep EF Core and ASP.NET package major versions compatible with the target runtime; build/test verifies the concrete package set.
- Angular 21 requires Node ^20.19.0, ^22.12.0 or ^24.0.0, TypeScript >=5.9 <6 and supported RxJS ^6.5.3 or ^7.4.0: [Angular compatibility table](https://angular.dev/reference/versions). Installed Node 20.18.0 fails that minimum. Build frontend in a pinned compatible Node 22 container; do not alter global Node.
- PostgreSQL uses the [PostgreSQL License](https://www.postgresql.org/about/licence/). Pin a supported database image and verify Npgsql provider/runtime compatibility with an actual database integration test.
- RabbitMQ is a separate service; runtime connection, durable queues and retry semantics require tests, not merely a running container.

## Inventory gate

The implementation changes concurrently. This note is not an exhaustive dependency bill of materials or a passed license/vulnerability scan. Before release, capture:

1. `dotnet list IntegrationHub.slnx package --include-transitive` and `dotnet list IntegrationHub.slnx package --vulnerable --include-transitive`.
2. Frontend `npm ci`, `npm ls --all` and `npm audit --json` under the compatible Node container.
3. Exact container tags/digests, package lockfiles and relevant LICENSE/NOTICE records from restored packages.
4. Outcome, command exit code, date and unresolved advisories in TEST_REPORT; review runtime image security separately.

NuGet dependencies should use explicit versions and committed restore locks where practical. npm should use exact direct versions plus package-lock. Image tags pin versions; content digests offer stronger reproducibility and should be added after verified image resolution. Never claim every dependency is safe merely because a package restore succeeds.
