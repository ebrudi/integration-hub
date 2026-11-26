# Frontend dependency decisions

| Dependency | Exact version | Declared license | Purpose |
| --- | --- | --- | --- |
| Angular core/common/compiler/forms/platform-browser | 21.2.26 | MIT | Application framework |
| Angular CDK | 21.2.14 | MIT | Accessible drag and drop |
| RxJS | 7.8.2 | Apache-2.0 | Angular reactive infrastructure |
| tslib | 2.8.1 | 0BSD | TypeScript runtime helpers |
| Angular compiler-cli | 21.2.26 | MIT | AOT production compilation |
| esbuild | 0.28.1 | MIT | Production bundling |
| Babel core | 7.29.7 | MIT | Official Angular linker execution |
| TypeScript | 5.9.3 | Apache-2.0 | Static typing |
| Playwright Test | 1.58.2 | Apache-2.0 | Browser verification |

Angular 21 requires Node ^20.19.0, ^22.12.0 or ^24.0.0 and TypeScript >=5.9.0 <6.0.0. The Docker build uses Node 22.22.0; the host Node 20.18.0 is not used to compile Angular. Angular packages share the same patch version, with CDK using a compatible 21.2 patch.

Official compatibility source: https://angular.dev/reference/versions
License sources: https://github.com/angular/angular/blob/main/LICENSE, https://github.com/angular/components/blob/main/LICENSE, https://github.com/ReactiveX/rxjs/blob/master/LICENSE.txt, https://github.com/microsoft/TypeScript/blob/main/LICENSE.txt, https://github.com/microsoft/tslib/blob/main/LICENSE.txt, https://github.com/microsoft/playwright/blob/main/LICENSE

These are dependency license declarations, not a legal review or a choice of license for IntegrationHub. The root project license remains an owner decision. Transitive packages and advisories should be checked from the committed package lock using npm audit and the project's release review.
