using System.Security.Cryptography;
using IntegrationHub.Application.Security;

namespace IntegrationHub.Infrastructure.Protocols;

/// <summary>Local mounted-file provider only. It is not a KMS service or automatic rotation implementation.</summary>
public sealed class FileCredentialKeyProvider(string directory) : ICredentialKeyProvider
{
    public const string KeyId = "protocol-master-v1";
    public async ValueTask<CredentialKeyMaterial> GetKeyAsync(string keyId, CancellationToken cancellationToken = default)
    {
        if (keyId != KeyId) throw new ArgumentException("Unknown credential key identifier.");
        cancellationToken.ThrowIfCancellationRequested();
        await using var stream = new FileStream(Path.Combine(directory, "master.key"), FileMode.Open, FileAccess.Read, FileShare.Read, 33, FileOptions.Asynchronous | FileOptions.SequentialScan);
        if (stream.Length != 32) throw new CryptographicException("Invalid credential key length.");
        var buffer = new byte[33];
        try
        {
            var count = 0;
            while (count < buffer.Length)
            {
                var read = await stream.ReadAsync(buffer.AsMemory(count), cancellationToken);
                if (read == 0) break;
                count += read;
            }
            if (count != 32) throw new CryptographicException("Credential key changed or has invalid length.");
            return new CredentialKeyMaterial(buffer.AsSpan(0, 32).ToArray());
        }
        finally { CryptographicOperations.ZeroMemory(buffer); }
    }
}
