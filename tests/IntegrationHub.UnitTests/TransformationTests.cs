using IntegrationHub.Application;
using System.Text.Json.Nodes;

namespace IntegrationHub.UnitTests;
public class TransformationTests
{
    readonly TransformationEngine engine = new();
    [Fact]
    public void XmlNamespaceAndRepeatedElementsArePreserved()
    {
        var json = JsonNode.Parse(engine.Transform("<o xmlns='urn:test'><i>1</i><i>2</i></o>", "XML", "JSON"));
        Assert.Equal("2", json!["o"]!["i"]![1]!.GetValue<string>());
    }

    [Fact]
    public void XxeIsRejected()
    {
        Assert.ThrowsAny<Exception>(() => engine.Parse("<!DOCTYPE a [<!ENTITY x SYSTEM 'file:///secret'>]><a>&x;</a>", "XML"));
    }

    [Fact]
    public void CsvQuotedCommaAndNewline()
    {
        var node = engine.Parse("name,note\r\n\"A,B\",\"line1\nline2\"", "CSV");
        Assert.Equal("A,B", node[0]!["name"]!.GetValue<string>());
        Assert.Equal("line1\nline2", node[0]!["note"]!.GetValue<string>());
    }

    [Fact]
    public void InvalidCsvRejected()
    {
        Assert.Throws<ArgumentException>(() => engine.Parse("a,b\n1", "CSV"));
        Assert.Throws<ArgumentException>(() => engine.Parse("a,a\n1,2", "CSV"));
    }

    [Fact]
    public void JsonNullDecimalAndEscapingXml()
    {
        var xml = engine.Transform("{\"price\":1.25,\"note\":\"<&\",\"none\":null}", "JSON", "XML");
        Assert.Contains("1.25", xml);
        Assert.Contains("&lt;&amp;", xml);
        Assert.Contains("nil=\"true\"", xml);
    }

    [Fact]
    public void SafeMappingNestedNumbersConstants()
    {
        var mapped = engine.Map(JsonNode.Parse("{\"customer\":{\"name\":\"Ada\"},\"amount\":\"12.50\"}"), [new("customer.name", "buyer.name", "uppercase"), new("amount", "total", "number"), new(null, "currency", "constant", "TRY")]);
        Assert.Equal("ADA", mapped["buyer"]!["name"]!.GetValue<string>());
        Assert.Equal(12.50m, mapped["total"]!.GetValue<decimal>());
    }

    [Fact]
    public void MissingRequiredFieldFails()
    {
        Assert.Throws<ArgumentException>(() => engine.Map(new JsonObject(), [new("missing", "name", Required: true)]));
    }

    [Fact]
    public void UnknownRulesAndOversizeRejected()
    {
        Assert.Throws<ArgumentException>(() => engine.Map(new JsonObject(), [new(null, "x", "eval")]));
        Assert.Throws<ArgumentException>(() => engine.Parse(new string ('x', 1_000_001), "JSON"));
    }

    [Fact]
    public void CsvRoundTrip()
    {
        const string csv = "id,name\r\n1,\"A, B\"";
        var back = engine.Transform(engine.Transform(csv, "CSV", "JSON"), "JSON", "CSV");
        Assert.Equal("A, B", engine.Parse(back, "CSV")[0]!["name"]!.GetValue<string>());
    }

    [Fact]
    public void NilXmlRoundTrip()
    {
        var xml = engine.Transform("{\"empty\":null}", "JSON", "XML");
        Assert.Null(engine.Parse(xml, "XML")["Root"]!["empty"]);
    }

    [Fact]
    public void NullPayloadAndRuleAreRejected()
    {
        Assert.Throws<ArgumentException>(() => engine.Parse(null!, "JSON"));
        Assert.Throws<ArgumentException>(() => engine.Map(new JsonObject(), [null!]));
    }

    [Fact]
    public void ConcatenationLimitIsEnforcedBeforeOutputExpansion()
    {
        var source = new JsonObject
        {
            ["a"] = new string ('a', 60000)
        };
        Assert.Throws<ArgumentException>(() => engine.Map(source, [new("a,a", "result", "concat")]));
    }
}
