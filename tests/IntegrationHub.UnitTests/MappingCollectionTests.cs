using IntegrationHub.Application;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace IntegrationHub.UnitTests;

public class MappingCollectionTests
{
    readonly TransformationEngine engine = new();
    static string Rules(params MappingRule[] rules) => JsonSerializer.Serialize(rules);
    static MappingRule Array(string source, string target, params MappingRule[] items) => new(source, target, "array", Rules(items));
    const string Lookup = "{\"values\":{\"A\":\"Active\",\"a\":\"lowercase\",\"\":\"Empty\"},\"default\":\"Unknown\"}";

    [Fact]
    public void RepeatingOrdersMapRelativeSourcesAndTypedValues()
    {
        var source = JsonNode.Parse("{\"lines\":[{\"sku\":\"one\",\"qty\":\"2\"},{\"sku\":\"two\",\"qty\":\"3\"}]} ");
        var result = engine.Map(source, [Array("lines", "order.items", new("sku", "code", "uppercase"), new("qty", "quantity", "number"))]);
        Assert.Equal("ONE", result["order"]!["items"]![0]!["code"]!.GetValue<string>());
        Assert.Equal(3m, result["order"]!["items"]![1]!["quantity"]!.GetValue<decimal>());
        Assert.Equal("one", source!["lines"]![0]!["sku"]!.GetValue<string>());
    }

    [Fact]
    public void NestedArraysMapEachLevelWithoutReadingSiblingOrOuterPaths()
    {
        var rule = Array("orders", "orders", new("id", "id"), Array("lines", "items", new("sku", "code"), new("qty", "amount", "multiply", "2")));
        var result = engine.Map(JsonNode.Parse("{\"id\":\"OUTER\",\"orders\":[{\"id\":\"a\",\"lines\":[{\"sku\":\"x\",\"qty\":2},{\"sku\":\"y\",\"qty\":4}]},{\"id\":\"b\",\"lines\":[]}]}"), [rule]);
        Assert.Equal("a", result["orders"]![0]!["id"]!.GetValue<string>());
        Assert.Equal(8m, result["orders"]![0]!["items"]![1]!["amount"]!.GetValue<decimal>());
        Assert.Empty(result["orders"]![1]!["items"]!.AsArray());
    }

    [Fact]
    public void NullItemsSupportDefaultAndMissingOptionalFields()
    {
        var result = engine.Map(JsonNode.Parse("{\"items\":[null,{}, {\"name\":\"Ada\"}]}"), [Array("items", "items", new("name", "name", "default", "Anonymous"), new("absent", "optional"))]);
        Assert.Equal("Anonymous", result["items"]![0]!["name"]!.GetValue<string>()); Assert.Null(result["items"]![1]!["optional"]);
        Assert.Equal("Ada", result["items"]![2]!["name"]!.GetValue<string>());
        Assert.Throws<ArgumentException>(() => engine.Map(JsonNode.Parse("{\"items\":[null]}"), [Array("items", "items", new MappingRule("name", "name", Required: true))]));
    }

    [Theory]
    [InlineData("A", "Active")]
    [InlineData("a", "lowercase")]
    [InlineData("B", "Unknown")]
    [InlineData("", "Empty")]
    public void LookupIsOrdinalAndFallsBack(string source, string expected)
    {
        var result = engine.Map(new JsonObject { ["status"] = source }, [new("status", "state", "lookup", Lookup)]);
        Assert.Equal(expected, result["state"]!.GetValue<string>());
    }

    [Fact]
    public void LookupMissingNullAndLiteralCodeAreDataOnly()
    {
        Assert.Equal("Empty", engine.Map(new JsonObject(), [new("missing", "x", "lookup", Lookup)])["x"]!.GetValue<string>());
        var literal = "{\"values\":{\"A\":\"${code()}\"},\"default\":\"fallback\"}";
        Assert.Equal("${code()}", engine.Map(JsonNode.Parse("{\"x\":\"A\"}"), [new("x", "result", "lookup", literal)])["result"]!.GetValue<string>());
        Assert.Throws<ArgumentException>(() => engine.Map(JsonNode.Parse("{\"x\":{}}"), [new("x", "result", "lookup", Lookup)]));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"values\":{},\"default\":1}")]
    [InlineData("{\"values\":{\"A\":1},\"default\":\"x\"}")]
    [InlineData("{\"values\":{\"A\":\"x\",\"A\":\"y\"},\"default\":\"z\"}")]
    [InlineData("{\"values\":{},\"default\":\"x\",\"default\":\"y\"}")]
    [InlineData("{\"values\":{},\"default\":\"x\",\"code\":\"bad\"}")]
    [InlineData("{\"values\":[],\"default\":\"x\"}")]
    [InlineData("{invalid")]
    public void RejectsInvalidLookupImportWithoutSample(string config) => Assert.Throws<ArgumentException>(() => engine.ValidateRules([new("status", "state", "lookup", config)]));

    [Theory]
    [InlineData("{}")]
    [InlineData("[null]")]
    [InlineData("[{\"target\":\"x\",\"target\":\"y\"}]")]
    [InlineData("[{\"target\":\"x\",\"Target\":\"y\"}]")]
    [InlineData("[{\"target\":\"x\",\"required\":\"true\"}]")]
    [InlineData("[{\"target\":\"x\",\"code\":\"eval\"}]")]
    [InlineData("[{\"target\":\"x\",\"operation\":\"eval\"}]")]
    [InlineData("[{\"target\":\"x\"},{\"target\":\"x.child\"}]")]
    public void RejectsInvalidItemRuleImportsWithoutSample(string config) => Assert.Throws<ArgumentException>(() => engine.ValidateRules([new("items", "items", "array", config)]));

    [Fact]
    public void DefinitionValidationDoesNotExecuteDataDependentNestedRules()
    {
        engine.ValidateRules([Array("missing", "items", new("date", "date", "date", "yyyyMMdd", true), new("qty", "qty", "number", Required: true))]);
        Assert.Throws<ArgumentException>(() => engine.Map(new JsonObject(), [Array("missing", "items", new MappingRule("x", "x"))]));
        Assert.Throws<ArgumentException>(() => engine.Map(JsonNode.Parse("{\"missing\":{}}"), [Array("missing", "items")]));
    }

    [Fact]
    public void ArrayDepthIsLimitedToFourAndEmptyArraysWork()
    {
        MappingRule nested = new("value", "value");
        for (int i = 0; i < 4; i++) nested = Array("items", "items", nested);
        engine.ValidateRules([nested]);
        Assert.Empty(engine.Map(JsonNode.Parse("{\"items\":[]}"), [nested])["items"]!.AsArray());
        Assert.Throws<ArgumentException>(() => engine.ValidateRules([Array("items", "items", nested)]));
    }

    [Fact]
    public void FourNestedArrayLevelsExecuteWithLookupAtLeaf()
    {
        MappingRule nested = new("status", "state", "lookup", Lookup);
        JsonNode source = new JsonObject { ["status"] = "A" };
        for (int i = 0; i < 4; i++) { nested = Array("items", "items", nested); source = new JsonObject { ["items"] = new JsonArray(source) }; }
        JsonNode result = engine.Map(source, [nested]);
        for (int i = 0; i < 4; i++) result = result["items"]![0]!;
        Assert.Equal("Active", result["state"]!.GetValue<string>());
    }

    [Fact]
    public void ArrayCountAndGlobalWorkBudgetsAreEnforced()
    {
        var tooMany = new JsonObject { ["items"] = new JsonArray(Enumerable.Range(0, 201).Select(_ => (JsonNode?)new JsonObject()).ToArray()) };
        Assert.Throws<ArgumentException>(() => engine.Map(tooMany, [Array("items", "items")]));
        var source = new JsonObject { ["items"] = new JsonArray(Enumerable.Range(0, 200).Select(_ => (JsonNode?)new JsonObject()).ToArray()) };
        var manyRules = Enumerable.Range(0, 10).Select(i => new MappingRule(null, $"x{i}", "constant", "small")).ToArray();
        var error = Assert.Throws<ArgumentException>(() => engine.Map(source, [Array("items", "items", manyRules)]));
        Assert.Contains("2000", error.Message);
    }

    [Fact]
    public void LookupCountConfigAndNestedOutputExpansionStayBounded()
    {
        var lookup = new JsonObject { ["values"] = new JsonObject(Enumerable.Range(0, 201).Select(i => KeyValuePair.Create<string, JsonNode?>($"k{i}", JsonValue.Create("x")))), ["default"] = "x" };
        Assert.Throws<ArgumentException>(() => engine.ValidateRules([new("x", "x", "lookup", lookup.ToJsonString())]));
        Assert.Throws<ArgumentException>(() => engine.ValidateRules([new("x", "x", "lookup", new string('x', 100_001))]));
        var repeated = new JsonObject { ["items"] = new JsonArray(Enumerable.Range(0, 30).Select(_ => (JsonNode?)new JsonObject()).ToArray()) };
        var expansion = Array("items", "items", new MappingRule(null, "large", "constant", new string('x', 90_000)));
        Assert.Contains("2 MB", Assert.Throws<ArgumentException>(() => engine.Map(repeated, [expansion])).Message);
        Assert.Throws<ArgumentException>(() => engine.Map(JsonNode.Parse("{\"items\":[{\"value\":\"" + new string('x', 100_001) + "\"}]}"), [Array("items", "items", new MappingRule("value", "value"))]));
    }

    [Fact]
    public void DefinitionRuleBudgetAndPerCallExecutionBudgetsAreIndependent()
    {
        var children = Enumerable.Range(0, 10).Select(i => new MappingRule(null, $"v{i}", "constant", "small")).ToArray();
        var definition = Enumerable.Range(0, 200).Select(i => Array("items", $"group{i}", children)).ToArray();
        Assert.Contains("2000", Assert.Throws<ArgumentException>(() => engine.ValidateRules(definition)).Message);
        var source = new JsonObject { ["items"] = new JsonArray(Enumerable.Range(0, 200).Select(_ => (JsonNode?)new JsonObject()).ToArray()) };
        var simple = Array("items", "items", new MappingRule(null, "state", "constant", "ok"));
        Assert.Equal(200, engine.Map(source, [simple])["items"]!.AsArray().Count);
        Assert.Equal(200, engine.Map(source, [simple])["items"]!.AsArray().Count);
    }
}
