# Release preparation

Target: ebrudi/integration-hub. Local Phase II builds on the verified MVP; exact final evidence is in TEST_REPORT. No remote repository creation or push has been performed. The proposed project license is Apache-2.0; owner decision is still required, so no LICENSE file is present.

## Actual local development stages

Phase III stages: `d342017` secure protocol/EDI/XML/scheduler/schema backend; `4506b4b` workflow retry/idempotency/profile validation fixes; `76bba40` enterprise UI/browser/screenshots. Final automation/docs stage follows; inspect current `git log` for its actual hash. The original ten commits remain intact. Proposed release is **v0.1.0-beta**, not a published tag.

Local evidence: 473 tests/checks, seven healthy services, 28 PNGs and restart/performance evidence. OS image scan is blocked by public advisory DB download failure; see phase-iii/IMAGE_SCAN.md. Public release remains gated on this review, observed remote CI and owner decisions.

- `b2b9d55`: bounded workflow engine, RabbitMQ/outbox/retry/DLQ, EDI profiles, administration/security, additive migrations and backend tests.
- `f44c26f`: Angular workflow canvas, mapping trees/import-export, EDI/admin/localization, frontend/browser tests and actual screenshots.
- Automation/report stage follows those commits: hardened Compose, Phase II/production/restart scripts, CI definition, license inventory and final evidence. Inspect `git log -3 --oneline` for its actual resulting hash; this file does not invent a future hash.

The seven baseline commits remain intact. No artificial history or hosted CI result was created.

Before approval, inspect README/README.tr, docs/TEST_REPORT, KNOWN_ISSUES, THIRD_PARTY_NOTICES and the actual screenshots. Run scripts/Start.cmd, scripts/Test.cmd and scripts/E2E.cmd. Review the exact local diff/history and confirm that all data and credentials are synthetic Development defaults.

Owner approval must identify project license and repository visibility. Only after that approval should an authorized session execute creation/publication, for example:

```powershell
# After explicit owner approval only; these commands have NOT been executed.
gh repo create ebrudi/integration-hub --public --source . --remote origin
# Review repository metadata and branch before publishing.
git push -u origin main
```

If the repository already exists, inspect it first and avoid overwriting history. Do not fabricate commits, passing CI badges or release assets. Remote CI must be observed against the exact pushed commit before claiming it passed. A release tag comes after successful checks and a final source/license review.

The project scripts resolve Docker only for their own process. They do not change execution policy, global Node, Codex settings or other applications. Stop.cmd preserves volumes; no cleanup command should delete persistent data without explicit approval.

## Proposed repository metadata (not applied)

- Description: B2B integration workspace with .NET 10, Angular, bounded visual workflows, safe mapping, RabbitMQ outbox and scoped EDI inspection.
- Topics: b2b-integration, dotnet, angular, postgresql, data-mapping, middleware, docker.
- Visibility: public only after owner approval.
- License recommendation: Apache-2.0, decision pending.
- Release draft: .github/RELEASE_DRAFT.md; requested v0.1.0-beta remains unpublished. Historical 0.1/0.2 development entries and package assembly versions do not imply public releases.
