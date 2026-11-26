# License decision support — owner approval pending

No final IntegrationHub license has been chosen or added. Existing third-party licenses remain applicable independently of the eventual project license.

| Aspect | MIT | Apache-2.0 |
|---|---|---|
| Commercial use/modification/distribution | Permitted with notice conditions | Permitted with license/notice conditions |
| Redistribution | Preserve copyright and permission notice | Include license, preserve relevant notices, identify modified files; preserve applicable NOTICE attribution |
| Patent terms | No explicit patent grant in text | Explicit contributor patent license and patent-litigation termination provisions |
| Warranty/liability | Disclaimed | Disclaimed |

The [MIT text](https://opensource.org/license/mit) is shorter. [Apache-2.0](https://www.apache.org/licenses/LICENSE-2.0) offers explicit patent terms useful for an enterprise integration portfolio. Apache-2.0 remains the recommendation, subject to the owner's decision; this is engineering guidance, not legal advice.

The repository's pinned dependency declarations and `THIRD_PARTY_NOTICES.md` were reviewed: .NET packages include permissive MIT/Apache/BSD alternatives; RabbitMQ.Client offers an Apache branch; SSH.NET is MIT. npm packages and Python mock dependency notices must travel with redistribution. Paramiko's LGPL obligations are not replaced by selecting MIT or Apache for IntegrationHub: preserve its license, upstream source/change information and the separately packaged local mock's dependency availability. Existing notices retain third-party copyright/contact attribution; these are intentionally public upstream credits.

No licensed EDI standard documents or proprietary partner mappings are included by this review; the eight profiles are explicitly limited synthetic examples and are not certified standard implementations. Before publication rerun lockfile/notice validation after any dependency change and obtain the owner's final project-license approval.
