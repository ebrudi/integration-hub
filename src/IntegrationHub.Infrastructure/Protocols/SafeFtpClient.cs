using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using IntegrationHub.Application.Protocols;

namespace IntegrationHub.Infrastructure.Protocols;

// Intentionally small passive FTP adapter for the configured isolated mock only.
// It never trusts a PASV response's host, accepts filesystem paths or follows redirects.
internal sealed class SafeFtpClient(string host,int port):IAsyncDisposable
{
    private readonly TcpClient client=new();
    private NetworkStream stream=null!;
    private StreamReader reader=null!;
    public async Task Connect(string username,string password,CancellationToken ct)
    {
        await client.ConnectAsync(host,port,ct);stream=client.GetStream();reader=new StreamReader(stream,Encoding.ASCII,false,1024,true);
        await Reply([220],ct);await Command("USER "+username,[331],ct);await Command("PASS "+password,[230],ct);await Command("TYPE I",[200],ct);
    }
    private async Task<string> Line(CancellationToken ct)
    {
        var result=new StringBuilder();var ch=new char[1];
        while(await reader.ReadAsync(ch,ct)>0)
        {
            if(ch[0]=='\n')return result.ToString().TrimEnd('\r');
            if(result.Length>=1024)throw new IOException("FTP control response exceeds bounds.");result.Append(ch[0]);
        }
        throw new IOException("FTP control connection closed.");
    }
    private async Task<string> Reply(int[] expected,CancellationToken ct)
    {
        var first=await Line(ct);
        if(first.Length<3||!int.TryParse(first[..3],out var code))throw new IOException("Invalid FTP response.");
        if(first.Length>3&&first[3]=='-')
        {
            var ended=false;
            for(var i=0;i<30;i++){var next=await Line(ct);if(next.StartsWith(first[..3]+" ",StringComparison.Ordinal)){ended=true;break;}}
            if(!ended)throw new IOException("FTP multiline response exceeds bounds.");
        }
        if(!expected.Contains(code))throw new IOException("FTP operation rejected with status "+code+".");
        return first;
    }
    private async Task<string> Command(string command,int[] expected,CancellationToken ct)
    {
        if(command.Length>1024||command.Any(char.IsControl))throw new ArgumentException("Invalid FTP command.");
        await stream.WriteAsync(Encoding.ASCII.GetBytes(command+"\r\n"),ct);return await Reply(expected,ct);
    }
    private async Task<TcpClient> Passive(CancellationToken ct)
    {
        var reply=await Command("EPSV",[229],ct);
        var match=Regex.Match(reply,"\\(\\|\\|\\|(\\d{1,5})\\|\\)",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));
        if(!match.Success||!int.TryParse(match.Groups[1].Value,out var dataPort)||dataPort is <1024 or >65535)throw new IOException("Invalid FTP passive port.");
        var data=new TcpClient();
        // Use the already authenticated control peer's address, never a server-supplied host.
        try{await data.ConnectAsync(((System.Net.IPEndPoint)client.Client.RemoteEndPoint!).Address,dataPort,ct);return data;}
        catch{data.Dispose();throw;}
    }
    public async Task<string[]> List(CancellationToken ct)
    {
        using var data=await Passive(ct);await Command("NLST",[125,150],ct);
        var bytes=await ProtocolService.ReadBounded(data.GetStream(),ct);await Reply([226],ct);
        var names=new UTF8Encoding(false,true).GetString(bytes).Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries);
        if(names.Length>100)throw new ArgumentException("File listing exceeds 100 entries.");
        foreach(var name in names)ProtocolPolicy.FileName(name);return names;
    }
    public async Task<byte[]> Download(string file,CancellationToken ct)
    {
        ProtocolPolicy.FileName(file);using var data=await Passive(ct);await Command("RETR "+file,[125,150],ct);
        var bytes=await ProtocolService.ReadBounded(data.GetStream(),ct);await Reply([226],ct);return bytes;
    }
    public async Task Upload(string file,byte[] bytes,CancellationToken ct)
    {
        ProtocolPolicy.FileName(file);if(bytes.Length>ProtocolPolicy.MaxBytes)throw new ArgumentException("Upload exceeds 1 MB.");
        using(var data=await Passive(ct)){await Command("STOR "+file,[125,150],ct);await data.GetStream().WriteAsync(bytes,ct);data.Client.Shutdown(SocketShutdown.Send);}
        await Reply([226],ct);
    }
    public ValueTask DisposeAsync(){reader?.Dispose();stream?.Dispose();client.Dispose();return ValueTask.CompletedTask;}
}
