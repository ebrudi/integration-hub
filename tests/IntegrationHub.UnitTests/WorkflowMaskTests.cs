using IntegrationHub.Application;
using IntegrationHub.Application.Workflows;
using System.Text.Json.Nodes;
using System.Xml.Linq;

namespace IntegrationHub.UnitTests;

public class WorkflowMaskTests
{
    [Theory]
    [InlineData("{ \"order\": 12, \"note\": \"synthetic\" }\r\n")]
    [InlineData("<order>\n  <id>12</id>\n</order>")]
    [InlineData("unstructured synthetic order 12")]
    [InlineData("")]
    public void PreservesBenignPayloadFormatting(string input) => Assert.Equal(input, WorkflowPayloadMask.Mask(input));

    [Fact]
    public void NullRemainsNull() => Assert.Null(WorkflowPayloadMask.Mask(null));

    [Fact]
    public void JsonNestedArraysAndObjectsMaskSensitiveFieldsCaseInsensitively()
    {
        const string input = "{\"order\":12,\"users\":[{\"EMAIL\":\"alice@example.invalid\",\"profile\":{\"Phone\":\"5550000\",\"password\":\"synthetic-a\"}},{\"Api_Key\":\"synthetic-b\",\"enabled\":true}],\"Authorization\":{\"nested\":\"synthetic-c\"}}";
        var output = WorkflowPayloadMask.Mask(input)!; var json = JsonNode.Parse(output)!;
        Assert.Equal(12, json["order"]!.GetValue<int>());
        Assert.Equal("[redacted]", json["users"]![0]!["EMAIL"]!.GetValue<string>());
        Assert.Equal("[redacted]", json["users"]![0]!["profile"]!["Phone"]!.GetValue<string>());
        Assert.Equal("[redacted]", json["users"]![0]!["profile"]!["password"]!.GetValue<string>());
        Assert.Equal("[redacted]", json["users"]![1]!["Api_Key"]!.GetValue<string>());
        Assert.True(json["users"]![1]!["enabled"]!.GetValue<bool>());
        Assert.Equal("[redacted]", json["Authorization"]!.GetValue<string>());
        Assert.DoesNotContain("synthetic-", output); Assert.DoesNotContain("alice@", output); Assert.DoesNotContain("5550000", output);
    }

    [Theory]
    [InlineData("passwd")]
    [InlineData("accessToken")]
    [InlineData("clientSecret")]
    [InlineData("credentials")]
    [InlineData("ssn")]
    [InlineData("cardNumber")]
    public void MasksKnownCredentialAndPersonalDataKeys(string key)
    {
        var payload = new JsonObject { [key] = "synthetic-sensitive", ["count"] = 2 }.ToJsonString();
        var result = JsonNode.Parse(WorkflowPayloadMask.Mask(payload)!)!;
        Assert.Equal("[redacted]", result[key]!.GetValue<string>()); Assert.Equal(2, result["count"]!.GetValue<int>());
    }

    [Fact]
    public void EscapedJsonPropertyNamesCannotBypassCredentialMasking()
    {
        const string payload = "{\"\\u0070assword\":\"synthetic-sensitive\",\"safe\":12}";
        var output = WorkflowPayloadMask.Mask(payload)!; var parsed = JsonNode.Parse(output)!;
        Assert.Equal("[redacted]", parsed["password"]!.GetValue<string>()); Assert.Equal(12, parsed["safe"]!.GetValue<int>());
        Assert.DoesNotContain("synthetic-sensitive", output);
    }

    [Fact]
    public void XmlMasksEverySiblingNestedAttributeAndNamespacedLocalName()
    {
        const string xml = "<order xmlns:p='urn:synthetic' id='12' APIKey='synthetic-key'><Email>first@example.invalid</Email><Email>second@example.invalid</Email><user Phone='5550000'><p:Secret>synthetic-secret</p:Secret><name>Ada</name></user><amount>25</amount></order>";
        var result = WorkflowPayloadMask.Mask(xml)!; var doc = XDocument.Parse(result);
        Assert.All(doc.Descendants("Email"), e => Assert.Equal("[redacted]", e.Value));
        Assert.Equal("[redacted]", doc.Root!.Attribute("APIKey")!.Value); Assert.Equal("[redacted]", doc.Descendants("user").Single().Attribute("Phone")!.Value);
        Assert.Equal("[redacted]", doc.Descendants(XName.Get("Secret", "urn:synthetic")).Single().Value);
        Assert.Equal("Ada", doc.Descendants("name").Single().Value); Assert.Equal("25", doc.Descendants("amount").Single().Value); Assert.Equal("12", doc.Root.Attribute("id")!.Value);
        Assert.DoesNotContain("@example.invalid", result); Assert.DoesNotContain("synthetic-secret", result);
    }

    [Fact]
    public void SensitiveXmlParentRedactsWholeSubtreeWithoutSkippingSibling()
    {
        var result = WorkflowPayloadMask.Mask("<root><credential><nested>synthetic-first</nested></credential><token>synthetic-second</token><safe>yes</safe></root>")!;
        var doc = XDocument.Parse(result);
        Assert.Equal("[redacted]", doc.Descendants("credential").Single().Value); Assert.Empty(doc.Descendants("nested"));
        Assert.Equal("[redacted]", doc.Descendants("token").Single().Value); Assert.Equal("yes", doc.Descendants("safe").Single().Value);
    }

    [Theory]
    [InlineData("password=synthetic;broken-json={")]
    [InlineData("Authorization: Bearer synthetic")]
    [InlineData("<root><token>synthetic")]
    [InlineData("{\"email\":\"synthetic@example.invalid\"")]
    [InlineData("{\"\\u0070assword\":\"synthetic-sensitive\"")]
    public void MalformedOrUnstructuredSensitivePayloadIsConservativelyRedacted(string payload) => Assert.Equal("[redacted unstructured payload]", WorkflowPayloadMask.Mask(payload));

    [Fact]
    public void XmlDtdCannotResolveEntitiesDuringMasking()
    {
        const string payload = "<!DOCTYPE root [<!ENTITY secret SYSTEM 'file:///synthetic-not-a-real-file'>]><root><token>&secret;</token></root>";
        Assert.Equal("[redacted unstructured payload]", WorkflowPayloadMask.Mask(payload));
    }

    [Fact]
    public void InspectionRejectsOversizedInputAndCapsRenderedSnapshots()
    {
        Assert.Equal("[payload exceeds inspection limit]", WorkflowPayloadMask.Mask(new string('x', 2_000_001)));
        Assert.Equal("abc", WorkflowPayloadMask.Mask("abcdef", 3));
        Assert.Equal("", WorkflowPayloadMask.Mask("abcdef", 0));
        var sensitive = WorkflowPayloadMask.Mask("{\"password\":\"synthetic\",\"safe\":\"hello\"}", 12)!;
        Assert.Equal(12, sensitive.Length); Assert.DoesNotContain("synthetic", sensitive);
    }

    [Fact]
    public void ExcessiveJsonAndXmlDepthFailClosedForSensitivePayloads()
    {
        var json = string.Concat(Enumerable.Repeat("{\"child\":", 70)) + "{\"password\":\"synthetic\"}" + new string('}', 70);
        var xml = string.Concat(Enumerable.Repeat("<child>", 70)) + "<password>synthetic</password>" + string.Concat(Enumerable.Repeat("</child>", 70));
        Assert.Equal("[redacted unstructured payload]", WorkflowPayloadMask.Mask(json));
        Assert.Equal("[redacted unstructured payload]", WorkflowPayloadMask.Mask(xml));
    }

    [Fact]
    public async Task MaskingDoesNotMutateWorkflowBusinessOutput()
    {
        const string body = "{\"password\":\"synthetic-business-value\",\"order\":12}";
        var graph = new WorkflowGraph("Synthetic masking boundary", [new("start", "Start"), new("end", "End")], [new("start", "end")]);
        var output = await new WorkflowEngine(new TransformationEngine()).Run(graph, new(body, "JSON"), new NoNetworkRuntime(), "mask-boundary");
        Assert.Equal(body, output.Output); Assert.DoesNotContain("synthetic-business-value", WorkflowPayloadMask.Mask(output.Output)); Assert.Equal(body, output.Output);
    }

    sealed class NoNetworkRuntime : IWorkflowRuntime
    {
        public Task<IReadOnlyList<MappingRule>> GetMapping(Guid id, CancellationToken ct) => throw new InvalidOperationException("Not used");
        public Task<string> Send(string connection, string method, string body, string key, CancellationToken ct) => throw new InvalidOperationException("No network permitted in mask tests");
    }
}
