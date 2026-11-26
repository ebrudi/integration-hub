# Known issues and limits

Updated 2026-11-26. Local beta scope is explicit; no full production or EDI certification claim.

- **BLOCKED:** current container OS vulnerability assessment. Three official Trivy DB downloads timed out;0/7 images scanned and trusted DB integrity unverified; scratch structure and embedded-age checks pass. Python advisory refresh was recovered via strict-HTTPS Windows curl with10 exact versions andzero entries; this does not clear OS vulnerabilities.
- **BLOCKED owner decisions:** final source license, author metadata disclosure/privacy plan, repository creation/visibility, push and release. No history rewrite is authorized.
- Retention is manual logical content erasure, disabled by default. Identity/idempotency, audit, metadata, broker envelopes and backups survive. No legal full-record erasure or automatic background purge. Restart invalidates previews. Failed messages are protected; terminal failed workflow content can be eligible.
- Credential key retrieval now has an asynchronous provider boundary and bounded local file implementation. No deployed KMS/HSM, rotation service, escrow or cloud provider.
- Encrypted database/protocol backup authentication and empty isolated database restore are tested. Full protocol extraction, broker reconstruction, offsite recovery, coordinated distributed snapshots and production RPO/RTO are NOT TESTED. ERP receipts remain process-local.
- Local TLS1.2/1.3 trust/hostname examples pass; public end-to-end deployment/certificate renewal/trusted-proxy setup are NOT TESTED.
- Fresh Compose rehearsal is local, reuses an existing frontend image and does not prove a clean-machine human install or isolated checkout. Early harness isolation/resource-health failures are recorded in TEST_REPORT.
- Fixed local HTTP/SOAP/FTP/SFTP profiles are not arbitrary destination/credential CRUD. FTP is visibly unencrypted. Transfers are flat bounded UTF-8 text; binary/resume/archive/stateful new-file tracking, FTPS, imported WSDL/codegen/WS-Security are deferred.
- Eight synthetic D96A/004010 EDI grammars support stated structural constraints, not full standards/partner conformance.
- Ordered XML infoset differs from lexical byte spelling/normalization. Legacy mapping projection still loses namespace/prefix/mixed-content fidelity.
- JSON Schema/XSD/CSV/EDI validation and numeric five-field cron are bounded subsets. Scheduler has20 definitions,60second minimum interval,366-day search, coalescing missed runs and leased execution; no distributed exactly-once orchestration.
- Partner workflow associations do not automatically trigger ingestion; monitoring polls; metadata export is current-page CSV. Historical broker DLQ envelopes differ from actionable database failures.
- EN/TR preferences/static labels are supported; dynamic backend diagnostics/status/date/native file-picker localization remains partial. Broader assistive-technology/accessibility certification is not claimed.
- Logout is client-side; account password/role/activity changes revoke later JWT use. No SSO/refresh-session registry.
- Production sustained capacity/HA, remote CI and independent clean-machine installation are untested. Small local perf observations are not SLOs.
- Public synthetic defaults remain in Git history and must never be reused elsewhere. Production rejects demo identities/public signing defaults; non-demo retained accounts still need review.
- Ignored partial Grype scratch3,648,778,240bytes remains after previous cleanup denial. No deletion or bypass was attempted.

See RELEASE_READINESS for authoritative gates and NEXT_STEPS for safe continuation.

API-authored workflows must supply canvas x/y coordinates: omitted positions are zero and overlap on load. No automatic graph layout is claimed; the visual editor can arrange/save a new version.
