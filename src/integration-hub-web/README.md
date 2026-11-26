# IntegrationHub web workspace

Angular 21.2.26, TypeScript 5.9.3, RxJS 7.8.2 and Angular CDK 21.2.14. This repository uses Node 22.22.0 in Docker; host Node 20.18.0 is below Angular 21's supported minimum.

```powershell
# Run from this directory, with Docker's binary directory available in this process PATH.
docker run --rm -v "${PWD}:/app" -w /app node:22.22.0-alpine npm ci
docker run --rm -v "${PWD}:/app" -w /app node:22.22.0-alpine npm run build
docker run --rm -v "${PWD}:/app" -w /app node:22.22.0-alpine npm test
```

The production nginx image proxies `/api` to the Compose `api:8080` service. Frontend port publishing is configured by the root Compose file. No tokens are written to localStorage, sessionStorage or cookies. A page refresh requires authentication again.

The mapping studio supports source-field discovery, CDK drag-and-drop, safe rule selection, preview, saved versions and loading previous versions. Schema arrays are treated as leaf values; arbitrary array-element editing is outside this MVP. Backend authorization remains authoritative; write controls reflect the current role.

The language switch translates core shell and introduction strings. Complete screen translation is tracked as follow-up work. Theme and language preferences remain in memory. Partner creation includes reactive form validation; partner editing and visual workflow editing are not presented as active controls in this release.

Unit tests verify nested schema discovery and operational status classification. The Playwright real-stack suite lives in `tests/e2e` at repository root. Run `scripts/E2E.cmd` from repository root; it configures the test module path and requires the Compose stack, browser binaries, and demo credentials. Screenshots capture the actual dashboard and mapping studio after authentication.

The production build uses Angular's own ngc compiler with strict template checking, followed by the official Angular linker and esbuild. The Angular CLI dependency graph was removed after a registry tarball timeout prevented installation. This keeps ahead-of-time compilation and strict CSP while reducing build dependencies. No runtime template compiler is bundled.

Mapping rules use an explicit operation allowlist: copy, constant, uppercase, lowercase, concat, default, number, date, add, multiply, boolean and conditional. Source and target paths are editable and bounded to 200 characters. Concatenation accepts comma-separated source paths and a literal separator in Value. Date values use approved output formats; arithmetic accepts invariant decimal operands; conditional Value is JSON with equals/then/else strings. The designer displays operation-specific syntax and output type hints. No expressions or user scripts are evaluated.
