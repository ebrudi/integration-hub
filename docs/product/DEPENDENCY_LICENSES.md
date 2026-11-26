# Direct dependency license inventory

Phase III recheck: eight restored project assets (including the standalone benchmark) contain the same 87 unique NuGet package/version entries and 14 distinct direct packages. SSH.NET 2026.0.1 is now a direct Infrastructure runtime reference as well as the existing test dependency. Ten exact Python pins and complete supplied notices are documented in [protocol license evidence](../phase-iii/PROTOCOL_LICENSES.md); the existing npm graph is unchanged. Package advisory results and blocked OS-image scanning are separate in TEST_REPORT.

Reviewed2026-11-26. Scope: explicit PackageReference entries in `src/**/*.csproj` and `tests/**/*.csproj`, plus direct dependencies/devDependencies in the frontend package.json. Versions are exact manifest pins at this snapshot. This is a declaration inventory, not legal advice, a full SBOM or a project license selection.

## NuGet

License declarations were read directly from restored NuGet cache `.nuspec` metadata for each listed version, including SSH.NET2026.0.1 after its restore completed.

| Package | Version | Declared license | Verification |
|---|---|---|---|
| Microsoft.AspNetCore.Authentication.JwtBearer |10.0.0|MIT|Cached nuspec expression|
| Microsoft.AspNetCore.OpenApi |10.0.0|MIT|Cached nuspec expression|
| Microsoft.OpenApi |2.7.5|MIT|Cached nuspec expression|
| Serilog.AspNetCore |10.0.0|Apache-2.0|Cached nuspec expression|
| Npgsql.EntityFrameworkCore.PostgreSQL |10.0.0|PostgreSQL|Cached nuspec expression|
| RabbitMQ.Client |7.3.0|Apache-2.0 OR MPL-2.0|Cached nuspec; Apache dependency option retained in root notices|
| Microsoft.Extensions.Hosting |10.0.13|MIT|Cached nuspec expression|
| Microsoft.Extensions.Http |10.0.0|MIT|Cached nuspec expression|
| coverlet.collector |6.0.4|MIT|Cached nuspec expression|
| Microsoft.NET.Test.Sdk |17.14.1|MIT|Cached nuspec expression|
| Testcontainers.PostgreSql |4.8.1|MIT|Cached nuspec expression|
| xunit |2.9.3|Apache-2.0|Cached nuspec expression|
| xunit.runner.visualstudio |3.1.4|Apache-2.0|Cached nuspec expression|
| SSH.NET |2026.0.1|MIT|Cached nuspec expression; [official NuGet metadata](https://www.nuget.org/packages/SSH.NET/2026.0.1)|

Repeated references across projects are deduplicated here. SSH.NET was updated during review from2025.1.0 after high-severity advisory findings; its explicit reference overrides Testcontainers' older transitive minimum. See security REVIEW and final test report for vulnerability scan scope.

License texts: [MIT](https://licenses.nuget.org/MIT), [Apache-2.0](https://licenses.nuget.org/Apache-2.0), [PostgreSQL](https://licenses.nuget.org/PostgreSQL).

## npm

Exact-version metadata was fetched from `https://registry.npmjs.org/{encoded-package}/{version}`. All13 current direct package records below were successfully returned across the initial and follow-up exact-version requests. The earlier Playwright timeout was resolved by a successful retry.

| Package | Version | Declared license | Verification |
|---|---|---|---|
| @angular/common |21.2.26|MIT|Exact-version registry metadata|
| @angular/compiler |21.2.26|MIT|Exact-version registry metadata|
| @angular/core |21.2.26|MIT|Exact-version registry metadata|
| @angular/forms |21.2.26|MIT|Exact-version registry metadata|
| @angular/platform-browser |21.2.26|MIT|Exact-version registry metadata|
| @angular/cdk |21.2.14|MIT|Exact-version registry metadata|
| @angular/compiler-cli |21.2.26|MIT|Exact-version registry metadata|
| @babel/core |7.29.7|MIT|Exact-version registry metadata|
| esbuild |0.28.1|MIT|Exact-version registry metadata|
| rxjs |7.8.2|Apache-2.0|Exact-version registry metadata|
| tslib |2.8.1|0BSD|Exact-version registry metadata|
| typescript |5.9.3|Apache-2.0|Exact-version registry metadata|
| @playwright/test |1.58.2|Apache-2.0|Exact-version registry metadata (successful retry)|

The frontend switched from Angular CLI/build to Angular compiler-cli AOT plus Babel/esbuild after an actual CLI dependency installation timeout. The current direct inventory above reflects the lean build; the former CLI/build packages are no longer direct requirements. This note records the change without claiming the final install/build passed. See frontend [dependency notes](../../src/integration-hub-web/DEPENDENCIES.md). At the initial inspection package-lock was still being generated. It now exists; the completed lockfile/installed metadata inventory is recorded below.

## Containers and redistribution boundaries

- PostgreSQL17.9-alpine: server uses the [PostgreSQL License](https://www.postgresql.org/about/licence/).
- RabbitMQ4.2.5-alpine: server is MPL-2.0; [official source license](https://github.com/rabbitmq/rabbitmq-server/blob/v4.2.5/LICENSE). Network request to this exact source failed during review, so local image license-file confirmation remains pending.
- .NET SDK/runtime, Node22.22.0, nginx and Python images contain additional runtime and OS packages with their own licenses. This direct-package inventory does not clear those transitive container components. Record resolved image digests and generate a container SBOM before distribution.
- Docker Desktop terms are separate; this repository does not grant rights to third-party tooling.

MIT/0BSD/PostgreSQL and Apache-2.0 dependency declarations are compatible candidates for the proposed permissive portfolio release when notices and license obligations are retained. MPL-2.0 service distribution requires its own source/notice obligation review; it is not overridden by the application's chosen license. No project LICENSE file or final license grant is created here.

## Outstanding release evidence

1. Keep final SSH.NET license/vulnerability evidence aligned with the committed dependency graph (cached MIT declaration verified).
2. Preserve required notices for the completed npm lockfile inventory; current13 direct exact-version registry declarations and103 lockfile package records have now been inspected.
3. Review complete NuGet transitive license inventory, runtime images and required third-party NOTICE files.
4. Obtain owner approval for the IntegrationHub license and public publication separately.

## Restored transitive NuGet inventory

The current project assets and cached nuspec metadata were also inspected (application/test project files, deduplicated by package/version). [Machine-readable inventory](NUGET_LICENSE_INVENTORY.json) contains87 package/version entries:67 MIT,17 Apache-2.0,2 PostgreSQL and1 Apache-2.0 OR MPL-2.0. Of these,86 declarations come from cached nuspec expressions; the legacy URL-only `xunit.abstractions/2.0.3` entry was classified using the [official abstractions repository license](https://github.com/xunit/abstractions.xunit/blob/main/license.txt), which declares Apache-2.0. Its exact historical release tag was not resolved, so package-specific notice preservation should still be confirmed. No missing cached nuspec remained after invariant-case path normalization.

This includes direct and transitive restored package versions at the inspection snapshot. It does not replace package vulnerability scanning or include runtime framework/container OS contents. A license expression is recorded as declared metadata; required license/notice text still needs preservation for distribution.

## Completed npm lockfile inventory

After the lean install succeeded, `package-lock.json` v3 and installed package metadata were read directly. [Machine-readable inventory](NPM_LICENSE_INVENTORY.json) records103 dependency path/version entries (77 installed on the current platform;26 optional/platform-specific entries retained in the lockfile). This is a path-level count, so different paths may represent the same package/version.

| Declared license | Lockfile entries |
|---|---:|
| MIT |82|
| ISC |11|
| Apache-2.0 |7|
| CC-BY-4.0 |1|
| BSD-2-Clause |1|
| 0BSD |1|

No missing license declaration was found. All77 installed metadata license declarations matched their lockfile declarations. The remaining26 entries were inspected through locked metadata only. This checks declarations, not the legal provenance of every bundled source file. Frontend owner reported actual install audit78 packages,0 vulnerabilities; authoritative command/results remain in TEST_REPORT.

Specific obligations to retain in release preparation:

- `caniuse-lite@1.0.30001828` declares CC-BY-4.0 and includes its license text. Attribute the caniuse-lite browser compatibility data to its authors/project, link [source](https://github.com/browserslist/caniuse-lite) and [CC-BY-4.0](https://creativecommons.org/licenses/by/4.0/), and identify any modifications if the data is redistributed. It is a build-tool dependency here; do not assume all build dependencies are shipped in the browser bundle.
- `entities@9.0.0` declares BSD-2-Clause; retain its copyright, conditions and disclaimer in source/binary distribution notices as applicable.
- MIT/ISC packages require preservation of their applicable copyright/permission notices; Apache-2.0 packages require license and applicable notices, plus change notices when modified. tslib0BSD is permissive; preserve its supplied text in dependency notices for completeness.
- Actual application bundles and container images still need a distribution notice/SBOM check. No final IntegrationHub license is chosen by this inventory.


## Phase II backend package/distribution update

Re-enumerated all seven current project.assets.json files on 2026-11-26: 87 unique NuGet package/version records. Added RabbitMQ.Client 7.3.0 (Apache-2.0 OR MPL-2.0) and System.Threading.RateLimiting 8.0.0 (MIT). There are 14 distinct direct packages. The existing URL-only xunit.abstractions classification caveat remains. See the generated [table](NUGET_LICENSE_INVENTORY.md) and JSON inventory.

The RabbitMQ nupkg contains no standalone LICENSE/NOTICE files. Root THIRD_PARTY_NOTICES retains its nuspec copyright and the complete unmodified LICENSE dual-license declaration plus LICENSE-APACHE2 fetched from nuspec upstream commit 04db999754ef756a370a63633dee2a75bd44d882. Apache-2.0 is the dependency redistribution option only; the IntegrationHub license remains pending owner approval. The cached System.Threading.RateLimiting MIT license and its entire supplied third-party notices are also preserved. Supplied ecosystem notices can cover components beyond this assembly; this is not a complete container SBOM.

API and Worker Dockerfiles now copy root THIRD_PARTY_NOTICES.md into /app/THIRD_PARTY_NOTICES.md before USER app. Root final rebuild/inspection must verify that newly built images contain it; Dockerfile edits alone do not change existing images. Frontend notice packaging was not changed.

Correction to the Phase II security note: the RabbitMQ package contains net8.0/netstandard2.0 assets. The .NET 10 application consumes compatible net8.0 assets, with framework dependency pruning reflected in the restored graph. It does not contain a net10.0-specific assembly.
