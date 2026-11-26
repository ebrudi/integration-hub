# Roadmap

Updated 2026-11-26. A phase is complete only for the scope explicitly stated here; the complete enterprise roadmap is larger than the verified MVP.

| Phase | Current state | Remaining scope |
|---|---|---|
| 0 Environment audit | Complete | None for initial machine/repository audit |
| 1 Foundation | MVP verified | Production account provisioning/security operations |
| 2 Core integration | XML/JSON/CSV MVP verified | Throughput/retention engineering and broader schema fidelity |
| 3 Visual mapping | Designer/drag/preview/version and twelve bounded operations verified | Schema registry/tree editing/array iteration |
| 4 Workflow and messaging | Durable retry worker, Pending recovery, bounded backoff, basic partners, RabbitMQ service | Actual broker dispatch/outbox/DLQ, workflow designer/executor/versioning, partner edits/associations, secure connection registry |
| 5 Advanced integration | Synthetic EDI fixtures only | Explicit supported-profile EDI parsers; SOAP/FTP/SFTP/webhooks; complete TR localization/users/settings |
| 6 Quality/release | Local MVP checks, real screenshots, package audits/licenses, bilingual docs and CI definition | Remote CI run, OS image CVE scan, capacity tests, production hardening, owner license/publication decisions |

## Next delivery gates

1. Extend schema registry/tree editing and per-item arrays while preserving the verified twelve-operation deterministic rule contract.
2. Establish durable RabbitMQ outbox/acknowledgement/recovery semantics before replacing the current database polling path.
3. Add versioned workflow definitions and a bounded node executor with failure/retry history before exposing an editor as complete.
4. Extend partner/connection/user administration with secret management and explicit destination policies.
5. Implement EDI one declared grammar/version at a time, using fixtures as input rather than claiming fixture presence is support.
6. Keep every release gate observable. License recommendation is not approval; no public push/release is authorized.
