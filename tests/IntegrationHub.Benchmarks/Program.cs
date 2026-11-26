using System.Diagnostics;
using System.Text;
using System.Text.Json;
using IntegrationHub.Application;
using IntegrationHub.Application.Workflows;
using IntegrationHub.Application.XmlRoundtrip;

// Short, sequential, synthetic microbenchmarks. No claims about production capacity.
var engine = new TransformationEngine();
var csv = "id,name,amount\n" + string.Join('\n', Enumerable.Range(0, 100).Select(i => $"C{i},Synthetic customer {i},{i}.25"));
var xml = "<o:Order xmlns:o='urn:integrationhub:synthetic'><o:Id>1001</o:Id><o:Total>42.50</o:Total></o:Order>";
var json = engine.Transform(csv, "CSV", "JSON");
var graph = new WorkflowGraph("Bounded benchmark", [new("start", "Start"), new("map", "Transform", Config: new() { ["targetFormat"] = "JSON" }), new("end", "End")], [new("start", "map"), new("map", "end")]);
var results = new List<object>();
Measure("XML to JSON", 300, Encoding.UTF8.GetByteCount(xml), () => engine.Transform(xml, "XML", "JSON"));
Measure("CSV 100 rows to JSON", 100, Encoding.UTF8.GetByteCount(csv), () => engine.Transform(csv, "CSV", "JSON"));
Measure("JSON 100 rows to XML", 100, Encoding.UTF8.GetByteCount(json), () => engine.Transform(json, "JSON", "XML"));
Measure("Namespace infoset roundtrip", 200, Encoding.UTF8.GetByteCount(xml), () => XmlInfosetCodec.Serialize(XmlInfosetCodec.Parse(xml)));
var large = JsonSerializer.Serialize(new { value = new string('x', 250_000) });
Measure("Large JSON string to XML", 10, Encoding.UTF8.GetByteCount(large), () => engine.Transform(large, "JSON", "XML"));
var times = new List<double>(); var runtime = new NoNetworkRuntime();
for (var i = 0; i < 100; i++) { var sw = Stopwatch.StartNew(); var result = await new WorkflowEngine(engine).Run(graph, new(xml, "XML"), runtime, "benchmark"); if (result.Status != "Completed") throw new InvalidOperationException("Benchmark workflow failed."); times.Add(sw.Elapsed.TotalMilliseconds); }
times.Sort(); results.Add(new { scenario = "Three-node workflow without network", iterations = 100, medianMs = times[49], p95Ms = times[94] });
Console.WriteLine(JsonSerializer.Serialize(new { measuredAt = DateTimeOffset.UtcNow, framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription, os = System.Runtime.InteropServices.RuntimeInformation.OSDescription, logicalProcessors = Environment.ProcessorCount, workingSetBytes = Environment.WorkingSet, results, caveat = "Single-process synthetic smoke, sequential, warmup included separately; allocations are cumulative managed bytes, not retained memory or capacity." }, new JsonSerializerOptions { WriteIndented = true }));
void Measure(string name, int iterations, int bytes, Func<string> operation)
{
    for (var i = 0; i < 3; i++) _ = operation();
    var allocated = GC.GetTotalAllocatedBytes(true); var sw = Stopwatch.StartNew();
    for (var i = 0; i < iterations; i++) _ = operation();
    sw.Stop(); results.Add(new { scenario = name, iterations, inputBytes = bytes, elapsedMs = sw.Elapsed.TotalMilliseconds, operationsPerSecond = iterations / sw.Elapsed.TotalSeconds, allocatedBytes = GC.GetTotalAllocatedBytes(true) - allocated });
}
sealed class NoNetworkRuntime : IWorkflowRuntime
{
    public Task<IReadOnlyList<MappingRule>> GetMapping(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<string> Send(string connection, string method, string body, string idempotencyKey, CancellationToken cancellationToken) => throw new NotSupportedException();
}
