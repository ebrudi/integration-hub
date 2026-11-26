# Phase V license and publication privacy review

Date: 2026-11-26. Actual reviewer: `phase4_security`, reassigned by root for Phase V. No author configuration/history rewrite, source-license selection, external publication or repository write was performed.

## Executed bounded review

`python scripts/security-phase5-privacy.py` examined 371 tracked files, 19 commits and 603 unique historical blobs. No recognized Windows/macOS/Linux personal home-directory path was found in current/history content. An initial broad case-insensitive pattern matched legitimate `/api/users/...` routes; the scanner was corrected to distinguish case-sensitive POSIX home paths from API routes and rerun. No source content was removed to satisfy the check.

One distinct Git author identity uses a non-noreply email. The raw value is deliberately withheld. Public release still needs the owner's attribution/privacy decision. Recommendation for future commits: after explicit owner preference, use the account's GitHub-provided noreply identity in repository-local configuration. That would not remove existing author metadata; any history rewrite requires separate explicit authorization and a reviewed plan. Neither identity configuration nor history was changed here.

All 60 tracked PNG files were parsed for textual/EXIF metadata chunks; zero known email/private-path flags. The reviewer independently viewed `phase4-users.png` and `phase4-settings.png`: visible identities are synthetic development/test accounts, with no exposed password, real email or private home path. This sampled raster review does not claim exhaustive OCR/PII clearance of every screenshot. Root/UI owns wider visible-content verification and new Phase V screenshots must be reviewed before staging. Ignored evidence: `artifacts/phase5-privacy.json`.

Recognized file email contexts are synthetic examples or upstream-notice attribution; no unclassified context was found. The existing known private-prefix/name/size scanner was rerun: no selected secret/private-key matches. These bounded patterns cannot establish universal absence of arbitrary PII, proprietary code or secrets. Public demo defaults remain intentional synthetic fixtures and must not be reused.

## Dependency notices and source license

`python scripts/security-phase5-licenses.py` passed: 87/87 unique resolved NuGet package/version entries, 103/103 npm lock entries, ten exact Python pins; zero missing/extra NuGet/npm records or npm version mismatches. Root and protocol-mock notices are present. This is catalog coverage, not legal certification. No dependency was changed by this review.

MIT/Apache-2.0 comparison remains in the Phase IV license review. Apache-2.0 remains the recommendation because it includes explicit contributor patent terms; final choice belongs to the owner. No LICENSE file was added and no source grant was implied. Third-party notice obligations, including separately packaged mock Paramiko LGPL requirements, are unaffected by that future decision.

Reproduction: `python scripts/security-publication.py`; `python scripts/security-phase5-privacy.py`; `python scripts/security-phase5-licenses.py`. Recheck final staged files/new screenshots and the actual latest history before publication; counts above describe this executed checkpoint.


## Patched image helper notices

The secure PostgreSQL image now rebuilds gosu1.20 with Go1.27.4, adding an explicit source/binary redistribution obligation beyond the unchanged87/103/10 application-package catalogs. Read-only nonroot inspection verified four nonempty supplied files under `/usr/share/doc/integrationhub-gosu`: LICENSE-gosu and LICENSE-moby-user (Apache-2.0), LICENSE-go and LICENSE-x-sys (BSD-style Go notices). Root copies these from the verified source/module/toolchain build stage; evidence: `artifacts/phase5-gosu-notices-verify.log`. Preserve them with the image and reference this custom helper in final third-party notices. The application source license is still pending owner decision; these existing upstream terms do not select it.


## Historical raster identifiers - publication HOLD

Current screenshots are being regenerated from synthetic workspace definitions. A reviewer sampled the current `mapping-studio.png` and confirmed a generic Commerce/ERP mapping label. That does not clear prior PNG blobs in Git: historical saved mapping labels may contain an owner-identifying name even when payloads are synthetic. Their publication requires explicit owner review/consent or a separately approved privacy/removal plan. The raw name/email is not repeated here. Git author attribution is a separate owner decision. No historical image was deleted and no Git history was rewritten; this audit cannot claim universal absence of raster PII.

The main technical critical/high gate now passes against the exact reviewed deployed images, but these license/privacy owner gates remain **HOLD**. Four complete helper-component license texts were appended to `THIRD_PARTY_NOTICES.md` from the actual secure image; no IntegrationHub LICENSE was added.


## Exact staged checkpoint after frontend commit

After root's staging notification, the executed refresh covered **393 stage-0 index files,67 staged PNGs,21 commits and680 unique historical blobs**. Exact staged-blob review, working-tree review and historical-blob review are distinct scopes: the existing publication/privacy scripts read current files and history, while new `scripts/security-phase5-index.py` reads index blob contents directly without changing the index. All selected known-prefix/name/size checks passed; no recognized personal home path was found in current/history text. No staged key/dump/archive filename, file over1 MiB, unmerged entry or PNG metadata identity/path flag was reported. The one non-noreply author identity and historical raster owner-label HOLD remain unchanged; no raw author value was emitted.

The stage checker records outstanding unstaged tracked paths so that this checkpoint cannot be mistaken for a review of a future index. The newly created checker itself and later operational/final-document edits require root staging and a final repeat. `git diff --cached --check` passed. License catalog coverage remained87/103/10 with no mismatch. Ignored evidence: phase5-exact-index-review.json, phase5-privacy.json, phase5-license-catalog.json and stage-refresh logs. Ignored operational artifacts/credential logs are not cleared by these publication scans; root's separate local-helper-log risk gate remains authoritative.
