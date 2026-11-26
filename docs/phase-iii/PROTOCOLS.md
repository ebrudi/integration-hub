# Local protocol adapters

Phase III implementation checkpoint, 2026-11-26. Scope is six configured local profiles, not arbitrary Internet connection management. Existing two ERP profiles remain unchanged.

| Profile | Operations | Actual transport |
|---|---|---|
| local-http | GET, POST, PUT, PATCH, DELETE | Authenticated local HTTP /echo with headers, query, body, response/status inspection |
| local-soap11 | Echo, Fault | SOAP 1.1 XML envelopes and SOAPAction |
| local-soap12 | Echo, Fault | SOAP 1.2 envelopes and application/soap+xml action |
| local-ftp | list, upload, download | Passive FTP, UTF-8 text, bounded filename glob filtering |
| local-sftp | list, upload, download | SSH password authentication and mandatory pinned SHA256 host key |
| local-sftp-key | list, upload, download | SSH private-key authentication and the same mandatory host pin |

FTP is unencrypted and restricted to the isolated synthetic sandbox. No host ports are necessary for the Compose mock. No shell, SSH forwarding, arbitrary host, URL, directory traversal or user-supplied credential header is exposed. Only configured localhost/127.0.0.1/protocol-mock targets are accepted; HTTP proxies and redirects are disabled.

## API contract

- `GET /api/connectors`: metadata and allowed operations (authenticated).
- `GET /api/connectors/{id}/wsdl`: bounded self-contained WSDL 1.1 inspection, no import/include/network resolution (Operate).
- `POST /api/connectors/{id}/execute`: operation, optional body/path/headers/query/fileName/pattern, timeoutSeconds and maxAttempts (Operate).
- `GET /api/connectors/history`: latest 100 safe metadata audit entries.

Body is UTF-8 text. SOAP operation input is plain message text; the server builds an escaped envelope. It is not an arbitrary WSDL code generator or a free-form XML-operation runner. SOAP Fault is returned as structured code/reason alongside the real remote status. JSON/XML/CSV content is reported by format; file format is inferred from the validated filename. Root wires configured connector operations into the real workflow executor.

HTTP path is fixed /echo. Up to eight bounded query fields and eight allowlisted headers are accepted. Authorization is injected server-side from a runtime secret. Caller authorization/cookie/host headers are rejected. POST retries require an explicit idempotency key. Timeout is 1-10 seconds per attempt; attempts 1-3; concurrency four; upload/download/response limits 1 MB; file lists at most 100. FTP passive data connections use the authenticated control peer address, never a server-supplied host. Filename syntax excludes directories, '..', controls and non-ASCII characters; file content supports UTF-8 Unicode.

## Runtime credential boundary

The mock generates random FTP/SFTP passwords, an HTTP bearer token and an ECDSA P-256 client private key on first use. No fixed reusable password/private key is checked in. Secret files use AES-256-GCM envelopes: version byte 1, twelve-byte random nonce, ciphertext and sixteen-byte authentication tag, with the secret slot name as associated data. Ciphertext files are mode 0640 in a dedicated Docker volume owned by UID10001/GID2000; the independent 32-byte master key is stored in /run/protocol-keys/master.key on a separate volume. API mounts both read-only and joins GID2000. Decryption checks file sizes before allocation, verifies authentication and clears temporary .NET plaintext/key byte arrays. A wrong key or modified envelope fails closed.

The encrypted host SSH private key remains in the mock's separate /data/private directory. The public SHA256 pin is shared through a separate read-only API trust volume. The pin is provisioned through that local volume, not accepted from an untrusted network connection. A changed or absent pin fails closed.

This encrypts stored credentials, but is not a production KMS/HSM-backed enterprise vault: the local application can access the separate local master-key file by design. Production must provision independent secrets/pins with its secret-management system; there is no general credential CRUD screen. The mock's private state/secret/key volumes must be preserved across restart. Do not publish generated secret files or rewrite Git history.

## Tests and limits

Actual final focused results: **15 unit tests passed**, 117 ms; **one real Testcontainers scenario passed**, 88 seconds. Ignored TRX evidence: artifacts/phase3-protocol-tests/protocol-units-final.trx and protocol-integration-final.trx. The isolated integration scenario builds its own mock image, binds test ports to loopback only, copies encrypted credentials/key into a task-owned ignored artifacts directory and removes only that exact temporary directory/container/image. It exercises all five HTTP verbs, allowed headers/query escaping, real 503 retry to three attempts, one-second timeout, both SOAP versions/WSDL/Echo/Fault, FTP/SFTP password/SFTP private-key upload/download/filter, incorrect host-key rejection and wrong AES key failure.

Commands executed: dotnet restore IntegrationHub.slnx; dotnet build src/IntegrationHub.API --configuration Release --no-restore; focused dotnet test for ProtocolTests and ProtocolIntegrationTests; Docker mock builds; Python syntax compilation; Docker-installed dependency license extraction; public PyPI version-advisory queries. The first API compile passed with one nullable warning that was fixed; root subsequently compiled with zero warnings/errors. An initial real integration run failed at RSA client-key authentication after HTTP/SOAP/FTP/SFTP-password operations had succeeded. The client profile was changed to ECDSA P-256 and the full real scenario reran successfully, retaining mandatory host verification. No test was skipped or security policy relaxed.

The installed ten-pin Python dependency advisory check completed with zero entries reported by PyPI's per-version vulnerability feed; local artifact artifacts/phase3-python-advisories.json. This is limited feed coverage, not an OS image scan or guarantee of absence of vulnerabilities. All ten runtime dependency versions are pinned in requirements.txt; notices are supplied in the image and repository.

No FTPS, arbitrary binary files, resume/rename/delete, remote directory traversal, dynamic WSDL imports, generic authentication profiles, WS-Security, SOAP attachments or external interoperability certification is claimed. Scheduled polling can run configured workflow operations; a stateful file watcher with archival/new-file deduplication is separate scope. Current operation history is audit metadata, not an independent durable file-transfer ledger.
