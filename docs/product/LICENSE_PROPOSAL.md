# License decision record (proposal only)

No project license has been selected. No LICENSE file is installed by this proposal. The owner must approve the final choice before public release.

| Option | Portfolio fit | Main obligations/tradeoff |
|---|---|---|
| MIT | Simple permissive option, easy reuse | Preserve copyright and permission notice; no explicit patent license clause. |
| Apache-2.0 | Recommended for an enterprise integration portfolio | Explicit contributor patent grant and termination terms; retain applicable notices, license copy and change notices. More text than MIT. |
| GPL-3.0 | Consider only if reciprocal source sharing is a project goal | Distribution obligations may reduce adoption by organizations seeking permissive reuse; detailed compatibility review needed. |

Recommendation: Apache-2.0, pending owner approval. This is a project preference proposal, not legal advice or a declaration that dependencies have been fully cleared.

Primary texts: [MIT](https://opensource.org/license/mit), [Apache-2.0](https://www.apache.org/licenses/LICENSE-2.0), [GPL-3.0](https://www.gnu.org/licenses/gpl-3.0.html).

Before release, enumerate actual direct/transitive package versions and image licenses, preserve required third-party notices and verify copied assets. A project license does not override dependency licenses. Docker Desktop usage terms are distinct from licenses of the application and container images.
