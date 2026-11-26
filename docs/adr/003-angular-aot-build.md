# ADR 003 — Angular AOT compilation with a small build chain

Status: accepted, 2026-11-26.

The initial Angular CLI/build dependency installation failed after extensive network timeouts and rolled back package extraction. A retry-safe project-local npm cache was introduced; host-side public package downloads populated that cache without changing global Node or configuration.

Keep Angular 21, TypeScript 5.9, RxJS and CDK. Use Angular's official ngc compiler with strict template checking, its official partial-declaration linker, and esbuild to create the static production bundle. AOT is mandatory; ngJitMode is disabled and script CSP does not allow unsafe-eval. This reduces the installed build graph to 77 packages at the verified checkpoint instead of the larger CLI toolchain. package-lock.json pins the complete graph.

The build script replaces CLI convenience features; it does not replace Angular's compilation or browser runtime. Future routing/assets/style preprocessors must be explicitly integrated and tested. Dev-server and CLI schematics are not currently provided. Container Node 22 remains the supported build runtime; host Node 20 is used only for portable smoke and Playwright runner commands.

Third-party notices accompany the browser output. This decision does not select the IntegrationHub project license.
