using System.Security.Cryptography;
using System.Text;
using IntegrationHub.Application.Security;
using IntegrationHub.Infrastructure.Protocols;

namespace IntegrationHub.IntegrationTests;

public class CredentialKeyProviderTests
{
    [Fact]
    public void DisposingOwnedKeyErasesCallerBufferAndPreventsReuse()
    {
        var bytes=RandomNumberGenerator.GetBytes(32);
        var key=new CredentialKeyMaterial(bytes);
        key.Dispose(); key.Dispose();
        Assert.All(bytes,b=>Assert.Equal(0,b));
        Assert.Throws<ObjectDisposedException>(()=>key.Bytes);
    }

    [Fact]
    public async Task AsyncProviderDecryptsExistingEnvelopeAndDisposesKey()
    {
        var folder=Path.Combine(FindRoot(),"artifacts","key-provider-tests",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var key=RandomNumberGenerator.GetBytes(32);
        try
        {
            var plain=Encoding.UTF8.GetBytes("synthetic-test-credential");
            var envelope=new byte[29+plain.Length];envelope[0]=1;
            RandomNumberGenerator.Fill(envelope.AsSpan(1,12));
            using(var aes=new AesGcm(key,16))aes.Encrypt(envelope.AsSpan(1,12),plain,envelope.AsSpan(13,plain.Length),envelope.AsSpan(13+plain.Length,16),Encoding.UTF8.GetBytes("http-token"));
            await File.WriteAllBytesAsync(Path.Combine(folder,"http-token.enc"),envelope);
            var provider=new DelayedProvider(key);
            Assert.Equal("synthetic-test-credential",await ProtocolSecretEncryption.ReadAsync(folder,provider,"http-token"));
            Assert.All(provider.Last!,b=>Assert.Equal(0,b));
            await File.WriteAllBytesAsync(Path.Combine(folder,"master.key"),key);
            Assert.Equal("synthetic-test-credential",ProtocolSecretEncryption.Read(folder,folder,"http-token"));
            await File.WriteAllBytesAsync(Path.Combine(folder,"ftp-password.enc"),envelope);
            await Assert.ThrowsAnyAsync<CryptographicException>(()=>ProtocolSecretEncryption.ReadAsync(folder,provider,"ftp-password").AsTask());
            Assert.All(provider.Last!,b=>Assert.Equal(0,b));
        }
        finally { CryptographicOperations.ZeroMemory(key); Directory.Delete(folder,true); }
    }

    [Theory]
    [InlineData(31)] [InlineData(33)]
    public async Task LocalProviderRejectsWrongSize(int length)
    {
        var folder=Path.Combine(FindRoot(),"artifacts","key-provider-tests",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(folder,"master.key"),new byte[length]);
            await Assert.ThrowsAsync<CryptographicException>(()=>new FileCredentialKeyProvider(folder).GetKeyAsync(FileCredentialKeyProvider.KeyId).AsTask());
        }
        finally { Directory.Delete(folder,true); }
    }

    [Fact]
    public async Task LocalProviderRejectsUnknownIdentifierAndCancellationBeforeIO()
    {
        var provider=new FileCredentialKeyProvider("does-not-exist");
        await Assert.ThrowsAsync<ArgumentException>(()=>provider.GetKeyAsync("../other").AsTask());
        using var cancellation=new CancellationTokenSource();cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>provider.GetKeyAsync(FileCredentialKeyProvider.KeyId,cancellation.Token).AsTask());
    }

    private sealed class DelayedProvider(byte[] source):ICredentialKeyProvider
    {
        public byte[]? Last { get; private set; }
        public async ValueTask<CredentialKeyMaterial> GetKeyAsync(string keyId,CancellationToken cancellationToken=default)
        {
            Assert.Equal(FileCredentialKeyProvider.KeyId,keyId);await Task.Yield();cancellationToken.ThrowIfCancellationRequested();
            Last=source.ToArray();return new CredentialKeyMaterial(Last);
        }
    }
    private static string FindRoot(){var path=new DirectoryInfo(AppContext.BaseDirectory);while(path is not null&&!File.Exists(Path.Combine(path.FullName,"AGENTS.md")))path=path.Parent;return path?.FullName??throw new DirectoryNotFoundException();}
}
