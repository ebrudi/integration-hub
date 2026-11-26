using System.Net;
using System.Net.Sockets;
using System.Text;
using DotNet.Testcontainers.Builders;
using IntegrationHub.Application.Protocols;
using IntegrationHub.Infrastructure.Protocols;

namespace IntegrationHub.IntegrationTests;

public class ProtocolIntegrationTests
{
    [Fact]
    public async Task RealLocalHttpSoapFtpAndPinnedSftpPasswordAndKey()
    {
        using var deadline=new CancellationTokenSource(TimeSpan.FromMinutes(4));var ct=deadline.Token;
        var root=FindRoot();var passive=FreePort();
        await using var image=new ImageFromDockerfileBuilder().WithDockerfileDirectory(Path.Combine(root,"src","protocol-mock")).WithName("integrationhub-protocol-test:"+Guid.NewGuid().ToString("N")).Build();
        await image.CreateAsync(ct);
        await using var mock=new ContainerBuilder().WithImage(image).WithPortBinding(8080,true).WithPortBinding(2121,true).WithPortBinding(2222,true).WithPortBinding(passive,passive)
            .WithEnvironment("FTP_PASSIVE_MIN",passive.ToString()).WithEnvironment("FTP_PASSIVE_MAX",passive.ToString())
            .WithCreateParameterModifier(p=>{foreach(var bindings in p.HostConfig.PortBindings.Values)foreach(var binding in bindings)binding.HostIP="127.0.0.1";})
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r=>r.ForPort(8080).ForPath("/health"))).Build();
        await mock.StartAsync(ct);
        var files=Path.Combine(root,"artifacts","protocol-test-secrets",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(files);
        try
        {
            foreach(var name in new[]{"ftp-password","sftp-password","http-token","client-key"})await File.WriteAllBytesAsync(Path.Combine(files,name+".enc"),await mock.ReadFileAsync("/run/protocol-secrets/"+name+".enc",ct),ct);
            await File.WriteAllBytesAsync(Path.Combine(files,"master.key"),await mock.ReadFileAsync("/run/protocol-keys/master.key",ct),ct);
            await File.WriteAllBytesAsync(Path.Combine(files,"host.sha256"),await mock.ReadFileAsync("/run/protocol-trust/host.sha256",ct),ct);
            using var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false});
            var service=new ProtocolService(new($"http://127.0.0.1:{mock.GetMappedPublicPort(8080)}","127.0.0.1",mock.GetMappedPublicPort(2121),mock.GetMappedPublicPort(2222),files,files,files),http);
            foreach(var method in ProtocolPolicy.Methods)
            {
                var result=await service.Execute("local-http",new(method,Body:"{\"synthetic\":true}",Headers:new(){{"X-Correlation-ID","test-correlation"}},Query:new(){{"search","a & b"}}),ct);
                Assert.Equal(200,result.StatusCode);Assert.Contains(method,result.Body);Assert.Contains("test-correlation",result.Body);Assert.Contains("a & b",result.Body);
            }
            var unavailable=await service.Execute("local-http",new("GET",Query:new(){{"status","503"}},MaxAttempts:3),ct);Assert.Equal(503,unavailable.StatusCode);Assert.Equal(3,unavailable.Attempts);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>service.Execute("local-http",new("GET",Query:new(){{"delay","2"}},TimeoutSeconds:1),ct));
            foreach(var profile in new[]{"local-soap11","local-soap12"})
            {
                var description=await service.InspectWsdl(profile,ct);Assert.Equal(2,description.Operations.Count);
                var echo=await service.Execute(profile,new("Echo",Body:"Unicode \u0130 & <safe>"),ct);Assert.Equal(200,echo.StatusCode);Assert.Contains("&lt;safe&gt;",echo.Body);
                var fault=await service.Execute(profile,new("Fault",Body:"synthetic"),ct);Assert.Equal(500,fault.StatusCode);Assert.Equal("Synthetic SOAP fault",fault.Fault!.Reason);
            }
            foreach(var profile in new[]{"local-ftp","local-sftp","local-sftp-key"})
            {
                var listing=await service.Execute(profile,new("list",Pattern:"*.csv"),ct);Assert.Contains(listing.Files,x=>x.Name=="customers.csv");
                var name=profile+"-roundtrip.csv";const string body="Id,Name\n1,Synthetic Unicode \u0130\n";
                await service.Execute(profile,new("upload",Body:body,FileName:name),ct);
                var download=await service.Execute(profile,new("download",FileName:name),ct);Assert.Equal(body,download.Body);Assert.Equal("CSV",download.Format);
            }
            var pinFile=Path.Combine(files,"host.sha256");var original=await File.ReadAllTextAsync(pinFile,ct);await File.WriteAllTextAsync(pinFile,"SHA256:"+new string('A',43),ct);
            await Assert.ThrowsAnyAsync<Exception>(()=>service.Execute("local-sftp",new("list"),ct));await File.WriteAllTextAsync(pinFile,original,ct);
            var keyPath=Path.Combine(files,"master.key");var key=await File.ReadAllBytesAsync(keyPath,ct);await File.WriteAllBytesAsync(keyPath,System.Security.Cryptography.RandomNumberGenerator.GetBytes(32),ct);
            await Assert.ThrowsAnyAsync<System.Security.Cryptography.CryptographicException>(()=>service.Execute("local-http",new("GET"),ct));await File.WriteAllBytesAsync(keyPath,key,ct);
        }
        finally
        {
            // Exact task-owned temporary path under the project artifacts directory only.
            if(Path.GetFullPath(files).StartsWith(Path.Combine(root,"artifacts")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))Directory.Delete(files,true);
        }
    }
    private static int FreePort(){var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();var port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();return port;}
    private static string FindRoot(){var path=new DirectoryInfo(AppContext.BaseDirectory);while(path is not null&&!File.Exists(Path.Combine(path.FullName,"IntegrationHub.slnx")))path=path.Parent;return path?.FullName??throw new InvalidOperationException("Project root not found.");}
}
