using System.Security.Cryptography;
using System.Text;
using IntegrationHub.Application.Security;

namespace IntegrationHub.Infrastructure.Protocols;

public static class ProtocolSecretEncryption
{
    public static string Read(string directory,string keyDirectory,string name)
        => ReadAsync(directory, new FileCredentialKeyProvider(keyDirectory), name).AsTask().GetAwaiter().GetResult();

    public static async ValueTask<string> ReadAsync(string directory, ICredentialKeyProvider keys, string name, CancellationToken cancellationToken = default)
    {
        if(name is not ("ftp-password" or "sftp-password" or "http-token" or "client-key"))throw new ArgumentException("Unknown secret slot.");
        var file=Path.Combine(directory,name+".enc");
        await using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read,8192,FileOptions.Asynchronous|FileOptions.SequentialScan);
        if(stream.Length is <30 or >16030)throw new CryptographicException("Invalid credential envelope.");
        var envelope=new byte[checked((int)stream.Length)];await stream.ReadExactlyAsync(envelope,cancellationToken);
        var extra=new byte[1];if(await stream.ReadAsync(extra,cancellationToken)!=0)throw new CryptographicException("Credential envelope changed or exceeds bounds.");
        using var key=await keys.GetKeyAsync(FileCredentialKeyProvider.KeyId,cancellationToken).ConfigureAwait(false);
        var plain=new byte[envelope.Length-29];
        try
        {
            if(envelope[0]!=1)throw new CryptographicException("Unsupported credential envelope.");
            using var aes=new AesGcm(key.Bytes.Span,16);
            aes.Decrypt(envelope.AsSpan(1,12),envelope.AsSpan(13,envelope.Length-29),envelope.AsSpan(envelope.Length-16,16),plain,Encoding.UTF8.GetBytes(name));
            var value=new UTF8Encoding(false,true).GetString(plain).Trim();
            if(value.Length is <16 or >16000 || value.Contains('\0'))throw new CryptographicException("Invalid runtime credential.");
            return value;
        }
        finally{CryptographicOperations.ZeroMemory(plain);}
    }
}
