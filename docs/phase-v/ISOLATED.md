# Synthetic regression workspace

`scripts/phase5-workspace.mjs` creates a private local test workspace from the **current resolved Compose configuration** and already-built images. It is separate from the main environment and never copies the owner's database, saved mapping, receipts or credentials. Root must finish candidate-image validation/building and explicitly authorize invocation before use:

```text
node scripts/phase5-workspace.mjs create --confirm-final-images
```

The script snapshots each exact local image ID, removes every resolved network/volume name and external flag, then resolves configuration again and rejects foreign resource names **before startup**. All seven services use a unique `integrationhub-phase5-qa-*` project, fresh named volumes and an isolated default network. Only API/web publish ports, assigned dynamically on `127.0.0.1`. Existing image health endpoints remain; bounded fixture startup grace accommodates the second stack. Main containers and all existing persistent volumes are untouched. No builds, pulls, source edits, global changes or public activation occur.

Fresh random database/broker/JWT/development passwords and the generated Compose configuration are stored only under ignored `artifacts/phase5/workspaces/<project>/`. `context.json` contains secrets, exact image IDs, the Compose path, API/web addresses and an `environment` object suitable for spawning local smoke/E2E commands. Never print the context or publish its contents. Windows file mode is not an ACL guarantee; keep the directory private with existing user-profile/workspace permissions. The stop command neither deletes that evidence nor removes persistent volumes.

Successful creation leaves the fixture **RUNNING** for root's serial smoke/browser/operations suites. Apply `context.environment` only to the child process, so `API_URL`, `BASE_URL`, `COMPOSE_PROJECT_NAME`, `COMPOSE_FILE`, `DEMO_PASSWORD` and Docker path point to the same fixture. Do not set the real owner's mapping-name override in synthetic E2E; the existing browser scenario creates synthetic mapping data when that override is absent. Public screenshots must contain only this synthetic workspace. Previously committed owner-label images/history still require the owner's publication decision; new captures do not rewrite history.

Optional `--enable-retention` enables manual retention execution **only in the fresh fixture** when a scoped positive test needs it; the default stays false. The main setting is never changed. The broker gets its own stable `rabbitmq` hostname inside the unique network, preserving a consistent node identity on subsequent fixture recreation.

Stop only this workspace after tests:

```text
node scripts/phase5-workspace.mjs stop --context artifacts/phase5/workspaces/<project>/context.json
```

Context/project/path ownership and actual container/network/volume prefixes are checked before stopping. Containers, generated configuration, secrets and all fresh volumes remain for review. No `down -v`, prune or persistent-data deletion is implemented. A failed startup stops only this project and records failure; it is never reported as a successful clean install. This is a local rehearsal, not production or independent clean-machine certification.

## Execution evidence

After root's explicit final-image handoff, creation completed with exit zero for `integrationhub-phase5-qa-035ad855`. All seven services were healthy on exclusively owned networks/volumes with pinned local image IDs. A subsequent `verify --context <path>` command independently passed read-only ownership, health and **four hub migration** assertions, exit zero. API: `http://127.0.0.1:32836`; web: `http://127.0.0.1:32837`. The secret-bearing ignored context is `artifacts/phase5/workspaces/integrationhub-phase5-qa-035ad855/context.json`; do not publish it.

Actual evidence: `artifacts/phase5/qa-workspace-create.log`, `artifacts/phase5/qa-workspace-verify.log`. The workspace was handed to root/UI **RUNNING**, with no authentication or smoke tests performed by this work package. Final image vulnerability verdicts and subsequent smoke/browser outcomes belong to root's consolidated reports; workspace startup is not itself a security-scan PASS.

A separate final patched operational clean-install rehearsal passed its 17 direct controls plus all 113 repeated API assertions, requiring four hub migrations and the exact new monitoring migration ID. It used exact existing image IDs without builds. That separate `integrationhub-phase4-clean-7f561163` project was stopped afterward with fresh volumes retained; the main/UI workspace above was not stopped or modified by those tests. See `QA.md` and ignored `artifacts/phase5/operational-final/clean-install.log`. A separate private-network production identity fixture passed nine controls, and a new isolated ERP fixture passed six contracts; neither shared the main Docker network or receipt ledger.

Root subsequently set the fixture retention flag back to false before the browser regression; recreating only its API changed the random API binding to port32838 (web32837 unchanged). Actual owned bindings were used for the final31/36/46 API suites and measured performance. Final23 Chrome passed and public captures are synthetic. After all checks, scoped stop exited0: only this workspace stopped, all persistent volumes/configuration retained. Main services were untouched by this stop.
