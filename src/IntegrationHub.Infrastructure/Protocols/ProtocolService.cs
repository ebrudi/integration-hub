using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using IntegrationHub.Application.Protocols;
using IntegrationHub.Application.Security;
using Renci.SshNet;

namespace IntegrationHub.Infrastructure.Protocols;

public sealed record ProtocolSettings(string HttpBase = "http://protocol-mock:8080", string Host = "protocol-mock", int FtpPort = 2121, int SftpPort = 2222, string SecretDirectory = "/run/protocol-secrets", string TrustDirectory = "/run/protocol-trust", string KeyDirectory = "/run/protocol-keys");
public sealed class ProtocolService(ProtocolSettings settings, HttpClient http, ICredentialKeyProvider? keyProvider = null) : IProtocolService
{
    private readonly ICredentialKeyProvider credentialKeys = keyProvider ?? new FileCredentialKeyProvider(settings.KeyDirectory);
    private static readonly SemaphoreSlim Slots=new(4,4);
    public IReadOnlyList<ConnectorProfile> Profiles {get;} = [
        new("local-http","Local REST echo","HTTP",ProtocolPolicy.Methods),
        new("local-soap11","Local SOAP 1.1","SOAP 1.1",["Echo","Fault"]),
        new("local-soap12","Local SOAP 1.2","SOAP 1.2",["Echo","Fault"]),
        new("local-ftp","Local FTP sandbox","FTP",ProtocolPolicy.FileOperations,"FTP is unencrypted. Isolated local synthetic files only."),
        new("local-sftp","Local SFTP password","SFTP",ProtocolPolicy.FileOperations),
        new("local-sftp-key","Local SFTP private key","SFTP",ProtocolPolicy.FileOperations)];
    private Uri BaseUri()
    {
        if(!Uri.TryCreate(settings.HttpBase,UriKind.Absolute,out var uri)||uri.Scheme!="http"||uri.Host is not ("protocol-mock" or "localhost" or "127.0.0.1")||uri.UserInfo.Length>0||uri.AbsolutePath!="/"||uri.Query.Length>0||uri.Fragment.Length>0)throw new ArgumentException("Only the configured local protocol mock is allowed.");
        return uri;
    }
    private void Host()
    {
        if(settings.Host is not ("protocol-mock" or "localhost" or "127.0.0.1") || settings.FtpPort is <1 or >65535 || settings.SftpPort is <1 or >65535)throw new ArgumentException("Only local configured file endpoints are allowed.");
    }
    private ValueTask<string> Secret(string file, CancellationToken ct)
    {
        return ProtocolSecretEncryption.ReadAsync(settings.SecretDirectory,credentialKeys,file,ct);
    }
    public async Task<SoapDescription> InspectWsdl(string profileId,CancellationToken ct)
    {
        if(profileId is not ("local-soap11" or "local-soap12"))throw new ArgumentException("Select a SOAP profile.");
        if(!await Slots.WaitAsync(0,ct))throw new ConnectorCapacityException();
        try
        {
            using var request=new HttpRequestMessage(HttpMethod.Get,new Uri(BaseUri(),"service?wsdl"));
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromSeconds(5));
            request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",await Secret("http-token",timeout.Token));
            using var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,timeout.Token);response.EnsureSuccessStatusCode();
            return SoapCodec.Describe(await Bounded(response.Content,timeout.Token));
        }
        finally{Slots.Release();}
    }
    public async Task<ConnectorResult> Execute(string profileId,ConnectorRequest request,CancellationToken ct)
    {
        ProtocolPolicy.ValidateProfile(profileId,request);
        var profile=Profiles.SingleOrDefault(x=>x.Id==profileId)??throw new ArgumentException("Unknown configured connector profile.");
        if(!profile.Operations.Contains(request.Operation,StringComparer.Ordinal))throw new ArgumentException("Operation is not supported by this profile.");
        if(!await Slots.WaitAsync(0,ct))throw new ConnectorCapacityException();
        var watch=Stopwatch.StartNew();
        try
        {
            for(var attempt=1;;attempt++)
            {
                using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);deadline.CancelAfter(TimeSpan.FromSeconds(request.TimeoutSeconds));
                try
                {
                    var result=profile.Protocol switch
                    {
                        "HTTP"=>await Http(profile,request,deadline.Token),
                        "SOAP 1.1" or "SOAP 1.2"=>await Soap(profile,request,deadline.Token),
                        "FTP"=>await Ftp(profile,request,deadline.Token),
                        _=>await Sftp(profile,request,deadline.Token)
                    };
                    if(result.StatusCode>=500 && result.Fault is null && attempt<request.MaxAttempts){await Task.Delay(100*attempt,ct);continue;}
                    return result with{DurationMs=watch.ElapsedMilliseconds,Attempts=attempt};
                }
                catch(Exception ex) when(attempt<request.MaxAttempts && !ct.IsCancellationRequested && ex is HttpRequestException or IOException or System.Net.Sockets.SocketException or OperationCanceledException or Renci.SshNet.Common.SshConnectionException or Renci.SshNet.Common.SshOperationTimeoutException)
                {await Task.Delay(100*attempt,ct);}
            }
        }
        finally{Slots.Release();}
    }
    private async Task<ConnectorResult> Http(ConnectorProfile profile,ConnectorRequest value,CancellationToken ct)
    {
        var query=value.Query is {Count:>0}?"?"+string.Join('&',value.Query.Select(x=>Uri.EscapeDataString(x.Key)+"="+Uri.EscapeDataString(x.Value))):"";
        using var request=new HttpRequestMessage(new HttpMethod(value.Operation),new Uri(BaseUri(),"echo"+query));
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",await Secret("http-token",ct));
        if(value.Operation is not ("GET" or "DELETE"))request.Content=new StringContent(value.Body??"",Encoding.UTF8,"application/json");
        foreach(var h in value.Headers??[])
            if(h.Key.Equals("Content-Type",StringComparison.OrdinalIgnoreCase))
            {if(!MediaTypeHeaderValue.TryParse(h.Value,out var contentType))throw new ArgumentException("Invalid Content-Type header.");if(request.Content is not null)request.Content.Headers.ContentType=contentType;}
            else request.Headers.Add(h.Key,h.Value);
        using var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
        return new(profile.Id,profile.Protocol,value.Operation,(int)response.StatusCode,await Bounded(response.Content,ct),"JSON",[],0);
    }
    private async Task<ConnectorResult> Soap(ConnectorProfile profile,ConnectorRequest value,CancellationToken ct)
    {
        var v12=profile.Id=="local-soap12";
        using var request=new HttpRequestMessage(HttpMethod.Post,new Uri(BaseUri(),v12?"soap12":"soap11"));
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",await Secret("http-token",ct));
        request.Content=new StringContent(SoapCodec.Request(value.Operation,value.Body,v12),Encoding.UTF8,v12?"application/soap+xml":"text/xml");
        if(v12)request.Content.Headers.ContentType!.Parameters.Add(new NameValueHeaderValue("action","\""+SoapCodec.ServiceNamespace+"/"+value.Operation+"\""));
        else request.Headers.Add("SOAPAction","\""+SoapCodec.ServiceNamespace+"/"+value.Operation+"\"");
        using var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
        var parsed=SoapCodec.Response(await Bounded(response.Content,ct),v12);
        return new(profile.Id,profile.Protocol,value.Operation,(int)response.StatusCode,parsed.Body,"XML",[],0,parsed.Fault);
    }
    private async Task<ConnectorResult> Ftp(ConnectorProfile profile,ConnectorRequest value,CancellationToken ct)
    {
        Host();await using var ftp=new SafeFtpClient(settings.Host,settings.FtpPort);
        await ftp.Connect("synthetic",await Secret("ftp-password",ct),ct);
        string body;var files=new List<ConnectorFile>();
        if(value.Operation=="list")
        {
            foreach(var name in (await ftp.List(ct)).Where(x=>Match(x,value.Pattern)).Take(101)){if(files.Count==100)throw new ArgumentException("File listing exceeds 100 entries.");files.Add(new(name,0));}
            body=JsonSerializer.Serialize(files,new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        else
        {
            var name=ProtocolPolicy.FileName(value.FileName??throw new ArgumentException("Filename required."));
            if(value.Operation=="upload"){await ftp.Upload(name,Encoding.UTF8.GetBytes(value.Body??""),ct);body=value.Body??"";}
            else body=new UTF8Encoding(false,true).GetString(await ftp.Download(name,ct));
        }
        return new(profile.Id,profile.Protocol,value.Operation,200,body,Format(value),files,0);
    }
    private async ValueTask<PrivateKeyFile> ReadPrivateKey(CancellationToken ct)
    {
        var bytes=Encoding.UTF8.GetBytes(await Secret("client-key",ct));
        try { using var stream=new MemoryStream(bytes);return new PrivateKeyFile(stream); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }
    private async Task<ConnectorResult> Sftp(ConnectorProfile profile,ConnectorRequest value,CancellationToken ct)
    {
        Host();var expected=File.ReadAllText(System.IO.Path.Combine(settings.TrustDirectory,"host.sha256"),Encoding.UTF8).Trim();
        if(!Regex.IsMatch(expected,"^SHA256:[A-Za-z0-9+/]{43}$",RegexOptions.CultureInvariant))throw new ArgumentException("Pinned host fingerprint required.");
        using var privateKey=profile.Id=="local-sftp-key"?await ReadPrivateKey(ct):null;
        AuthenticationMethod auth=privateKey is not null?new PrivateKeyAuthenticationMethod("synthetic",privateKey):new PasswordAuthenticationMethod("synthetic",await Secret("sftp-password",ct));
        using var client=new SftpClient(new ConnectionInfo(settings.Host,settings.SftpPort,"synthetic",auth){Timeout=TimeSpan.FromSeconds(value.TimeoutSeconds)});
        client.OperationTimeout=TimeSpan.FromSeconds(value.TimeoutSeconds);
        client.HostKeyReceived+=(_,e)=>e.CanTrust=CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes("SHA256:"+e.FingerPrintSHA256),Encoding.ASCII.GetBytes(expected));
        await client.ConnectAsync(ct);
        using var cancel=ct.Register(()=>client.Dispose());
        // Inspect directory-entry attributes before canonicalization, which can resolve symlinks.
        if(value.Operation!="list")
        {
            ProtocolPolicy.FileName(value.FileName??throw new ArgumentException("Filename required."));
            var inspected=0;
            await foreach(var entry in client.ListDirectoryAsync("/",ct))
            {
                if(++inspected>102)throw new ArgumentException("File listing exceeds 100 entries.");
                if(entry.Name==value.FileName&&entry.IsSymbolicLink)throw new ArgumentException("Symbolic links are prohibited.");
            }
        }
        string body;var files=new List<ConnectorFile>();
        if(value.Operation=="list")
        {
            await foreach(var file in client.ListDirectoryAsync("/",ct))
            {
                if(file.IsDirectory || file.IsSymbolicLink || !Match(file.Name,value.Pattern))continue;
                ProtocolPolicy.FileName(file.Name);
                if(files.Count==100)throw new ArgumentException("File listing exceeds 100 entries.");files.Add(new(file.Name,file.Length));
            }
            body=JsonSerializer.Serialize(files,new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        else
        {
            var name=ProtocolPolicy.FileName(value.FileName??throw new ArgumentException("Filename required."));var path="/"+name;
            if(value.Operation=="upload")
            {
                // Never follow a server-side symlink outside the configured sandbox.
                if(client.Exists(path)&&client.GetAttributes(path).IsSymbolicLink)throw new ArgumentException("Symbolic links are prohibited.");
                using var stream=client.Open(path,FileMode.Create,FileAccess.Write);await stream.WriteAsync(Encoding.UTF8.GetBytes(value.Body??""),ct);body=value.Body??"";
            }
            else
            {
                var attr=client.GetAttributes(path);if(attr.IsSymbolicLink||attr.Size>ProtocolPolicy.MaxBytes)throw new ArgumentException("File is unsafe or exceeds 1 MB.");
                using var stream=client.OpenRead(path);body=new UTF8Encoding(false,true).GetString(await ReadBounded(stream,ct));
            }
        }
        return new(profile.Id,profile.Protocol,value.Operation,200,body,Format(value),files,0);
    }
    private static string Format(ConnectorRequest value)=>value.Operation=="list"?"JSON":value.FileName?.EndsWith(".csv",StringComparison.OrdinalIgnoreCase)==true?"CSV":value.FileName?.EndsWith(".xml",StringComparison.OrdinalIgnoreCase)==true?"XML":value.FileName?.EndsWith(".json",StringComparison.OrdinalIgnoreCase)==true?"JSON":"TEXT";
    private static bool Match(string name,string? pattern)=>pattern is null||System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern,name,ignoreCase:false);
    private static async Task<string> Bounded(HttpContent content,CancellationToken ct)
    {
        if(content.Headers.ContentLength>ProtocolPolicy.MaxBytes)throw new ArgumentException("Response exceeds 1 MB.");
        await using var stream=await content.ReadAsStreamAsync(ct);return new UTF8Encoding(false,true).GetString(await ReadBounded(stream,ct));
    }
    internal static async Task<byte[]> ReadBounded(Stream stream,CancellationToken ct)
    {
        using var result=new MemoryStream();var buffer=new byte[8192];int read;
        while((read=await stream.ReadAsync(buffer,ct))>0){if(result.Length+read>ProtocolPolicy.MaxBytes)throw new ArgumentException("Response/file exceeds 1 MB.");await result.WriteAsync(buffer.AsMemory(0,read),ct);}
        return result.ToArray();
    }
}
