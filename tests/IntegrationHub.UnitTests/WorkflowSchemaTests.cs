using IntegrationHub.Application;
using IntegrationHub.Application.Workflows;

namespace IntegrationHub.UnitTests;
public class WorkflowSchemaTests
{
    sealed class Runtime : IWorkflowRuntime
    {
        public Task<IReadOnlyList<MappingRule>> GetMapping(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> Send(string connection, string method, string body, string idempotencyKey, CancellationToken ct) => throw new NotSupportedException();
        public Task<(string Kind, string Definition)> GetSchema(Guid id, CancellationToken ct) => Task.FromResult(("JSON", "{\"type\":\"object\",\"required\":[\"id\"]}"));
    }
    [Theory] [InlineData("{\"id\":1}", "Completed")] [InlineData("{}", "Failed")]
    public async Task RealSchemaValidationControlsWorkflowOutcome(string payload, string expected)
    {
        var graph = new WorkflowGraph("Schema test", [new("start", "Start"), new("validate", "Validate", Config: new() { ["schemaId"] = Guid.NewGuid().ToString() }), new("end", "End")], [new("start", "validate"), new("validate", "end")]);
        var result = await new WorkflowEngine(new()).Run(graph, new(payload, "JSON"), new Runtime(), "schema-test"); Assert.Equal(expected, result.Status);
    }
}
