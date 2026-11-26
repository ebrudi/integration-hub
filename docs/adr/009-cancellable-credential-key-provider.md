# ADR009: Cancellable credential-key retrieval

Accepted for the local beta,2026-11-26.

Credential decryption previously read its master-key file directly. Future provider integration needs a separate retrieval/failure boundary without changing existing encrypted state or activating a cloud service.

ICredentialKeyProvider retrieves disposable32-byte key material by an explicit key identifier with cancellation. The local mounted-file implementation accepts only protocol-master-v1, bounds reads, requires exactly32bytes and zeroes owned key material on disposal. Protocol decryption remains AES-256-GCM with existing v1 envelope/slot-associated data. Provider failure and cancellation fail closed; WSDL/protocol budgets include retrieval. Existing synchronous/constructor compatibility paths remain supported.

This is an extension boundary, not a cloud KMS, HSM, rotation, escrow or envelope-key migration implementation. A future provider must define custody, key identity/versioning, cancellation/deadline behavior and recovery before adoption. Managed credential strings cannot be deterministically erased; temporary plaintext/key byte buffers are zeroed. No paid service or external key upload was created.

Five provider tests and the preserved actual multi-protocol fixture passed; final backend totals include them once. Existing key/ciphertext/trust/data volumes remain unchanged.
