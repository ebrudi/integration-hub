# Release preparation

Target: ebrudi/integration-hub. Local MVP is verified; no remote repository creation or push has been performed. The proposed project license is Apache-2.0; owner decision is still required, so no LICENSE file is present.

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

- Description: B2B integration workspace with .NET 10, Angular, safe transformations, visual mapping and durable message monitoring.
- Topics: b2b-integration, dotnet, angular, postgresql, data-mapping, middleware, docker.
- Visibility: public only after owner approval.
- License recommendation: Apache-2.0, decision pending.
- Release draft: .github/RELEASE_DRAFT.md; version 0.1.0 remains unreleased until publication and observed CI.
