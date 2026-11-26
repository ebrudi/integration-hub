# ADR 008: Local protocol profiles, encrypted secrets and separate XML infoset

Status: accepted for local beta, 2026-11-26.

Six configured protocol profiles target one isolated project-owned mock. Credentials and file paths cannot be provided as arbitrary destinations. The adapters implement HTTP verbs, synthetic SOAP operations and bounded UTF-8 file operations. SFTP always checks a pinned host fingerprint before authentication. FTP is explicitly unencrypted and limited to synthetic local sandbox use.

Credentials use AES-256-GCM envelopes with filename-associated data. A separate master-key volume is mounted read-only by the API; the mock creates its runtime secrets and keys. This separates ciphertext from key storage but is not production KMS/HSM integration. No credential CRUD or general external connector registry is claimed.

The legacy XML mapping projection is preserved for compatibility. A separate ordered XML infoset represents namespaces/prefixes, attributes, mixed content, CDATA/comments/PI, repeated/empty elements, declarations and supported UTF encodings. XML parsing normalization means quote style, entity spelling and original line endings are not lexically preserved. DTD/network resolution is prohibited. The new model is explicitly selected, not silently substituted into existing mappings.
