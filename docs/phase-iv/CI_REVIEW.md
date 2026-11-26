# CI definition review

GitHub Actions has not run remotely. No passing badge or hosted result is claimed. The workflow uses standard ubuntu-latest jobs, read-only repository permission, locked package restore, pinned SDK/Node, actual backend/frontend/browser/Compose checks and teardown without volume deletion.

On 2026-11-26, read-only `git ls-remote` against the official actions repositories resolved the v4 references below. The workflow now pins those exact objects rather than mutable major-version tags:

| Official repository | Verified v4 SHA |
|---|---|
| actions/checkout |11d5960a326750d5838078e36cf38b85af677262|
| actions/setup-node |49933ea5288caeca8642d1e84afbd3f7d6820020|
| actions/setup-dotnet |67a3573c9a986a3f9c594539f4ab511d57bb3ce9|

No repository was created or pushed to obtain this metadata. The web metadata endpoint was unavailable; the official Git HTTPS reference query succeeded. This pins reviewed provenance, not a claim that every action's complete source/transitive execution has been independently audited.

The definition adds backup crypto/filesystem guards, real isolated restore, local TLS, documentation links and an isolated actual API-IP replacement/DNS recovery check. Main persistence also verifies authenticated routing through the web proxy after API restart. Local results do not imply Linux hosted execution. Fresh-volume install uses an existing frontend image and remains a separate local rehearsal. OS image current advisory gates remain blocked.

The backend job also runs the bounded exact-version Python advisory script. Its local strict-HTTPS Windows curl result is10pins/zero entries; hosted feed/network behavior remains unobserved.
