# Next steps

Updated 2026-11-26. Resume in C:/Projects/integration-hub on main. Read AGENTS.md, PROJECT_STATUS, TEST_REPORT, KNOWN_ISSUES and phase-ii/OWNERSHIP.md before edits.

## Verified delivery and continuation

Final 13-case browser suite, 11 frontend units, 199 backend units and 7 real container integration tests passed. Original API 31, Phase II API 35, production isolation 9 and ERP 6 checks passed. Six hardened services are healthy; restart retained 69 messages, 29 mapping versions, workflow/user/partner IDs and execution history. Actual screenshots, image user/read-only/capability/notice settings and UTF-8/links were inspected. See TEST_REPORT for scope and failures corrected.

Before resuming, inspect Git status/history and preserve the three new Phase II development stages (backend, UI, automation/docs). Do not rerun all tests for documentation-only changes; rerun the appropriate suites when behavior changes. Avoid concurrent login-heavy tools against the real rate limiter.

## Verified starting point

Baseline 113 checks was reverified before edits. Final counts above are the new separate suite results, not a sum of overlapping development runs. Source is frozen and local commits are recorded in RELEASE_PREPARATION.

Use scripts/Start.cmd, Test.cmd, E2E.cmd, Status.cmd and Stop.cmd. Test.cmd now includes the Phase II smoke. Production isolation can be checked separately with node scripts/production-security-check.mjs. Node scripts/persistence.mjs restarts only this project's PostgreSQL/API/worker and compares saved messages/mapping/workflow/users/partners/history. Existing execution policy blocks PowerShell scripts; do not bypass it. Docker executable is resolved project-locally; Angular builds use Node 22.22.0 in Docker.

## Next feature increments

Early CSV allocation limits and adversarial resource tests; namespace-preserving schema model; production provisioning/secret rotation/retention; secure connector registry then local SOAP/SFTP; more declared EDI profiles; event-triggered workflows and push monitoring. See ROADMAP/BACKLOG for acceptance scope.

Do not reset databases, remove volumes, modify Pawmora/global tools/Codex, rewrite Git history or publish. Public synthetic defaults already exist in history. Owner approval remains required for final project license/public repository/push. No paid/external service activation.
