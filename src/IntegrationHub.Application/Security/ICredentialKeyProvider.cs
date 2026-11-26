using System.Security.Cryptography;

namespace IntegrationHub.Application.Security;

/// <summary>Retrieves owned key material; a future KMS adapter may unwrap it without changing envelope consumers.</summary>
public interface ICredentialKeyProvider
{
    ValueTask<CredentialKeyMaterial> GetKeyAsync(string keyId, CancellationToken cancellationToken = default);
}

/// <summary>Owns one AES-256 key buffer. Providers transfer ownership; callers must dispose it after use.</summary>
public sealed class CredentialKeyMaterial : IDisposable
{
    private byte[]? key;
    public CredentialKeyMaterial(byte[] ownedKey)
    {
        ArgumentNullException.ThrowIfNull(ownedKey);
        if (ownedKey.Length != 32) throw new CryptographicException("AES-256 requires exactly 32 key bytes.");
        key = ownedKey;
    }
    public ReadOnlyMemory<byte> Bytes => key is { } value ? value : throw new ObjectDisposedException(nameof(CredentialKeyMaterial));
    public void Dispose()
    {
        var owned = Interlocked.Exchange(ref key, null);
        if (owned is not null) CryptographicOperations.ZeroMemory(owned);
    }
}
