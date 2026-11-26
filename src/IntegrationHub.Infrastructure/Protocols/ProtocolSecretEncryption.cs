using System.Security.Cryptography;
using System.Text;

namespace IntegrationHub.Infrastructure.Protocols;

public static class ProtocolSecretEncryption
{
    public static string Read(string directory,string keyDirectory,string name)
    {
        if(name is not ("ftp-password" or "sftp-password" or "http-token" or "client-key"))throw new ArgumentException("Unknown secret slot.");
        var file=Path.Combine(directory,name+".enc");var keyFile=Path.Combine(keyDirectory,"master.key");
        if(new FileInfo(keyFile).Length!=32 || new FileInfo(file).Length is <30 or >16030)throw new CryptographicException("Invalid credential envelope.");
        var envelope=File.ReadAllBytes(file);var key=File.ReadAllBytes(keyFile);var plain=new byte[envelope.Length-29];
        try
        {
            if(envelope[0]!=1)throw new CryptographicException("Unsupported credential envelope.");
            using var aes=new AesGcm(key,16);
            aes.Decrypt(envelope.AsSpan(1,12),envelope.AsSpan(13,envelope.Length-29),envelope.AsSpan(envelope.Length-16,16),plain,Encoding.UTF8.GetBytes(name));
            var value=new UTF8Encoding(false,true).GetString(plain).Trim();
            if(value.Length is <16 or >16000 || value.Contains('\0'))throw new CryptographicException("Invalid runtime credential.");
            return value;
        }
        finally{CryptographicOperations.ZeroMemory(key);CryptographicOperations.ZeroMemory(plain);}
    }
}
