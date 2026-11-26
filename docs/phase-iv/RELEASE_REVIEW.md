# Independent release/documentation QA review

Date: 2026-11-26. Actual reviewer: `phase4_security` (second independent QA/release task). Shared README/final release reports remain root-owned and were not edited by this reviewer. No public repository, CI run, push, license selection or history rewrite occurred.

## Executed checks

- `node scripts/docs-check.mjs --self-test`: PASS for Markdown/image/angle links, fence exclusion, Unicode/duplicate/code headings and explicit anchors.
- `node scripts/docs-check.mjs`: initial PASS, 66 Markdown files, 119 local targets, 55 external targets deliberately skipped, zero missing files/headings. Rerun after final reports are added. Script reads top-level Markdown plus all docs Markdown; it validates inline links and reference definitions. It does not fetch external URLs, validate API endpoints/examples, or interpret every Markdown extension/setext heading.
- License catalog comparison against current lockfiles: **87/87** unique resolved NuGet package/version entries, **103/103** npm lock entries and **10/10** Python pins covered by inventories. Zero missing/extra NuGet/npm records, zero npm version mismatches and zero missing Python pin records. Root and protocol-mock third-party notices exist. Ignored evidence: `artifacts/phase4-license-catalog.json`. This checks catalog coverage, not legal compliance of every transitive redistribution scenario.
- Initial local Git review: 14 commits, no selected private-key/token prefixes in 450 unique blobs. One non-noreply author identity requires publication privacy approval; values omitted. Publication scan must be rerun against the final index/commit.

## Root-owned edits required before the release gate

README/README.tr, PROJECT_STATUS, NEXT_STEPS and RELEASE_PREPARATION still describe the historical 473/28/Phase III evidence and preview-only retention at the time of review. Preserve historical reports, but make current top-level summaries point to the actual final Phase IV outcomes and new scanner evidence. Replace blanket retention-enforcement deferral with the precise manual content-erasure scope, default-disabled configuration and isolated synthetic test result. Describe the credential provider as an extension boundary with a local file implementation; it is not a working cloud KMS or rotation service. Keep blocked image/Python scans explicit and avoid a current total before final sequential test results settle.

The current CI definition uses free `ubuntu-latest` hosted jobs, read-only repository permission, locked NuGet restore, pinned SDK/Node and frontend lockfile, actual backend/frontend/Compose/browser test commands, and teardown without `-v`. No CI success badge or hosted-run proof is claimed. Actions use version tags (`@v4`), not immutable commit SHAs: a supply-chain improvement remains to pin reviewed exact action commits after upstream verification. Add the new docs checker and backup/TLS/isolated-install checks deliberately if CI execution budget permits; their local results do not imply hosted success. This reviewer did not edit CI.

## Persistence handoff — not executed by this reviewer

`scripts/persistence.mjs` restarts **the main project** PostgreSQL/API/worker/protocol mock and waits for web/API/worker health. It snapshots messages, mapping IDs, workflow/user/partner/schema/schedule IDs, selected workflow history and retention policy, then confirms retained state and encrypted pinned SFTP access. It needs an exclusive main UI/auth/mutation slot and can take roughly two minutes. Run `node scripts/persistence.mjs` only after browser work is idle; set `DOCKER_EXE` when required. Active schedules can add execution rows between snapshots. No restart or data deletion was performed by this reviewer.

## Independent retention handoff

Root's implementation was reviewed independently: Admin/rate gate; default-disabled execution; signed actor-bound ten-minute plan; maximum 50 records; policy recheck; transactional replay lock and consumed-plan audit; terminal and pending-outbox checks; skip-locked candidates; transaction rollback on error. Stable message/idempotency identity and audit remain. Metadata and backups are not erased; restart invalidates outstanding approvals. Isolated execution tests belong to root's recorded gate, and no main-workspace erasure was performed by this reviewer. No blocking source defect was established by this bounded review.

Root follow-up: the mutable-action-tag finding was addressed with exact SHAs from official Git HTTPS refs on2026-11-26; see CI_REVIEW.md. Local backup/TLS/docs/DNS gates were added to the definition; hosted execution remains NOT TESTED. Root corrected the reported stale retention/README encoding/link summaries.

Final audit resolution: the earlier required root-summary/retention/README corrections and mutable-action-tag finding above are historical and now resolved. Current summaries report544 checks,21 Chrome,60 PNGs and Python PASS; actions use verified exact SHAs. OS scanning still BLOCKED. The final exact publication index is reviewed separately by root.
