using IntegrationHub.Application;
using IntegrationHub.Application.Protocols;
using IntegrationHub.Application.Workflows;

namespace IntegrationHub.UnitTests;
public class WorkflowProtocolRetryTests
{
    sealed class Runtime(int failures) : IWorkflowRuntime
    {
        public List<ConnectorRequest> Calls { get; } = [];
        public Task<IReadOnlyList<MappingRule>> GetMapping(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> Send(string connection, string method, string body, string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<WorkflowValue> ExecuteConnector(string connection, ConnectorRequest request, CancellationToken ct)
        { Calls.Add(request); return Calls.Count <= failures ? Task.FromException<WorkflowValue>(new HttpRequestException("Synthetic transport failure")) : Task.FromResult(new WorkflowValue("{}", "JSON")); }
    }
    [Theory] [InlineData(2, "Completed")] [InlineData(5, "Failed")]
    public async Task RetryNodeAppliesToProtocolsWithStableIdempotencyAndActualAttempts(int failures, string expected)
    {
        var graph = new WorkflowGraph("Protocol retries", [new("start", "Start"), new("retry", "Retry", Config: new() { ["maxAttempts"] = "3" }), new("http", "HttpRequest", Config: new() { ["connection"] = "local-http", ["operation"] = "POST", ["headers"] = "{\"Idempotency-Key\":\"user-static\"}" }), new("end", "End")], [new("start", "retry"), new("retry", "http"), new("http", "end")]);
        var runtime = new Runtime(failures); var result = await new WorkflowEngine(new()).Run(graph, new("{}", "JSON"), runtime, "stable-execution");
        Assert.Equal(expected, result.Status); Assert.Equal(3, runtime.Calls.Count); Assert.Equal(3, result.Results.Single(x => x.NodeId == "http").Attempts);
        Assert.Single(runtime.Calls.Select(x => x.Headers!["Idempotency-Key"]).Distinct()); Assert.All(runtime.Calls, x => Assert.Equal(1, x.MaxAttempts));
        Assert.All(runtime.Calls, x => Assert.Equal("stable-execution:http:1", x.Headers!["Idempotency-Key"]));
    }
    [Theory] [InlineData("local-soap11", "GET")] [InlineData("local-sftp", "download")] [InlineData("local-ftp", "upload")] [InlineData("local-http", "Echo")]
    public void IncompatibleOperationsAndMissingFilenamesFailBeforeRuntime(string connection, string operation)
    {
        var graph = new WorkflowGraph("Invalid profile", [new("start", "Start"), new("http", "HttpRequest", Config: new() { ["connection"] = connection, ["operation"] = operation }), new("end", "End")], [new("start", "http"), new("http", "end")]);
        Assert.Contains(WorkflowValidator.Validate(graph).Errors, x => x.NodeId == "http" && x.Code == "connector");
    }
}
