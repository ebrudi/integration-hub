using System.Text.RegularExpressions;

namespace IntegrationHub.Application.Protocols;

public sealed record ConnectorProfile(string Id, string Name, string Protocol, string[] Operations, string? Warning = null);
public sealed record ConnectorRequest(string Operation, string? Body = null, string? Path = null, Dictionary<string,string>? Headers = null, Dictionary<string,string>? Query = null, string? FileName = null, string? Pattern = null, int TimeoutSeconds = 5, int MaxAttempts = 1);
public sealed record ConnectorFile(string Name, long Size);
public sealed record SoapFault(string Code, string Reason);
public sealed record ConnectorResult(string ProfileId, string Protocol, string Operation, int StatusCode, string Body, string Format, List<ConnectorFile> Files, long DurationMs, SoapFault? Fault = null, int Attempts = 1);
public sealed record SoapOperation(string Name, string Action);
public sealed record SoapDescription(string TargetNamespace, List<SoapOperation> Operations, string Wsdl);
public sealed class ConnectorCapacityException() : InvalidOperationException("Connector concurrency limit reached.");
public interface IProtocolService
{
    IReadOnlyList<ConnectorProfile> Profiles { get; }
    Task<ConnectorResult> Execute(string profileId, ConnectorRequest request, CancellationToken ct);
    Task<SoapDescription> InspectWsdl(string profileId, CancellationToken ct);
}
public static partial class ProtocolPolicy
{
    public const int MaxBytes = 1_000_000;
    public static readonly string[] Methods = ["GET", "POST", "PUT", "PATCH", "DELETE"];
    public static readonly string[] FileOperations = ["list", "download", "upload"];
    public static void Validate(ConnectorRequest r)
    {
        ArgumentNullException.ThrowIfNull(r);
        if (r.Operation is null || r.Operation.Length > 32 || r.TimeoutSeconds is < 1 or > 10 || r.MaxAttempts is < 1 or > 3) throw new ArgumentException("Bounded operation, 1-10 second timeout and 1-3 attempts required.");
        if (r.Body is { } body && (body.Contains('\0') || System.Text.Encoding.UTF8.GetByteCount(body) > MaxBytes)) throw new ArgumentException("Body maximum 1 MB without NUL.");
        if (r.Path is not null && r.Path != "/echo") throw new ArgumentException("Only the configured /echo path is permitted.");
        if (r.FileName is not null) FileName(r.FileName);
        if (r.Pattern is not null && (r.Pattern.Length > 80 || !Pattern().IsMatch(r.Pattern))) throw new ArgumentException("File filter accepts bounded ASCII filename characters and * or ? only.");
        if (r.Headers?.Count > 8 || r.Query?.Count > 8) throw new ArgumentException("Maximum eight headers/query fields.");
        if (r.Headers is not null && r.Headers.Keys.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=r.Headers.Count) throw new ArgumentException("Header names must be unique ignoring case.");
        foreach (var p in r.Headers ?? [])
            if (!new[] {"Accept", "Content-Type", "X-Correlation-ID", "X-Demo-Mode", "Idempotency-Key"}.Contains(p.Key, StringComparer.OrdinalIgnoreCase) || p.Value is null || p.Value.Length > 256 || p.Value.Any(char.IsControl)) throw new ArgumentException("Header not allowed or value exceeds bounds.");
        foreach (var p in r.Query ?? [])
            if (p.Key.Length is < 1 or > 40 || !Key().IsMatch(p.Key) || p.Value is null || p.Value.Length > 256 || p.Value.Any(char.IsControl)) throw new ArgumentException("Query field exceeds bounds.");
        if(r.MaxAttempts>1 && r.Operation=="POST" && !(r.Headers?.Any(x=>x.Key.Equals("Idempotency-Key",StringComparison.OrdinalIgnoreCase))??false)) throw new ArgumentException("POST retries require an explicit idempotency key.");
    }
    public static void ValidateProfile(string profileId, ConnectorRequest request)
    {
        Validate(request);
        var operations = profileId switch
        {
            "local-http" => Methods,
            "local-soap11" or "local-soap12" => new[] { "Echo", "Fault" },
            "local-ftp" or "local-sftp" or "local-sftp-key" => FileOperations,
            _ => throw new ArgumentException("Unknown configured connector profile.")
        };
        if (!operations.Contains(request.Operation, StringComparer.Ordinal)) throw new ArgumentException("Operation is not supported by this profile.");
        if (profileId is "local-ftp" or "local-sftp" or "local-sftp-key" && request.Operation is "upload" or "download" && request.FileName is null) throw new ArgumentException("File transfer requires a bounded filename.");
    }
    public static string FileName(string name)
    {
        if (name.Length is < 1 or > 100 || !Name().IsMatch(name) || name.Contains("..")) throw new ArgumentException("Use a simple ASCII filename without directories or traversal.");
        return name;
    }
    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9_.-]*$", RegexOptions.CultureInvariant)] private static partial Regex Name();
    [GeneratedRegex("^[A-Za-z0-9_.*?-]+$", RegexOptions.CultureInvariant)] private static partial Regex Pattern();
    [GeneratedRegex("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant)] private static partial Regex Key();
}
