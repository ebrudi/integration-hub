using IntegrationHub.Application;
using System.Text.Json.Nodes;

namespace IntegrationHub.UnitTests;
public class MappingOperationTests
{
    readonly TransformationEngine engine = new();
    JsonNode? Map(string? input, string operation, string? value = null) => engine.Map(new JsonObject { ["source"] = input }, [new("source", "result", operation, value)])["result"];
    [Theory]
    [InlineData("yyyy-MM-dd", "2026-11-26")]
    [InlineData("yyyyMMdd", "20261126")]
    [InlineData("dd.MM.yyyy", "26.11.2026")]
    [InlineData("O", "2026-11-26T10:15:00.0000000+03:00")]
    public void DateFormatsAreInvariantAndPreserveOffset(string format, string expected) => Assert.Equal(expected, Map("2026-11-26T10:15:00+03:00", "date", format)!.GetValue<string>());
    [Fact]
    public void MissingDateOffsetIsDeterministicallyUtc() => Assert.EndsWith("+00:00", Map("2026-11-26T10:15:00", "date", "O")!.GetValue<string>());
    [Theory]
    [InlineData("not-a-date", "yyyy-MM-dd")]
    [InlineData("2026-11-26", "yyyy/MM/dd")]
    [InlineData(null, "yyyyMMdd")]
    public void InvalidDatesAndUnapprovedFormatsFail(string? input, string format) => Assert.Throws<ArgumentException>(() => Map(input, "date", format));
    [Theory]
    [InlineData("add", "25.50", "10", "35.50")]
    [InlineData("multiply", "25.50", "2", "51.00")]
    [InlineData("add", "-2.5", "1.25", "-1.25")]
    public void DecimalArithmeticProducesNumericOutput(string op, string input, string operand, string expected) => Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), Map(input, op, operand)!.GetValue<decimal>());
    [Theory]
    [InlineData("add", "79228162514264337593543950335", "1")]
    [InlineData("multiply", "79228162514264337593543950335", "2")]
    [InlineData("add", "1", "bad")]
    [InlineData("multiply", "bad", "2")]
    [InlineData("add", "1", null)]
    public void InvalidOrOverflowArithmeticIsValidationError(string op, string input, string? operand) => Assert.Throws<ArgumentException>(() => Map(input, op, operand));
    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void BooleanProducesTypedBoolean(string input, bool expected) => Assert.Equal(expected, Map(input, "boolean")!.GetValue<bool>());
    [Theory]
    [InlineData("TRUE")]
    [InlineData("1")]
    [InlineData(null)]
    public void BooleanIsStrict(string? input) => Assert.Throws<ArgumentException>(() => Map(input, "boolean"));
    [Fact]
    public void ConditionalUsesOrdinalComparisonAndNeverEvaluatesSelectedText()
    {
        const string configuration = "{\"equals\":\"approved\",\"then\":\"READY\",\"else\":\"${process.exit()}\"}";
        Assert.Equal("READY", Map("approved", "conditional", configuration)!.GetValue<string>());
        Assert.Equal("${process.exit()}", Map("APPROVED", "conditional", configuration)!.GetValue<string>());
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("[]")]
    [InlineData("{\"equals\":1,\"then\":\"a\",\"else\":\"b\"}")]
    [InlineData("{\"equals\":\"x\",\"then\":\"a\"}")]
    [InlineData("{\"equals\":\"x\",\"then\":\"a\",\"else\":\"b\",\"code\":\"eval\"}")]
    [InlineData("{\"equals\":\"x\",\"equals\":\"x\",\"then\":\"a\",\"else\":\"b\"}")]
    public void UnsafeConditionalConfigurationsFail(string configuration) => Assert.Throws<ArgumentException>(() => Map("x", "conditional", configuration));
    [Fact]
    public void ConfigurationValidationDoesNotExecuteMissingSource()
    {
        engine.ValidateRules([new("missing", "date", "date", "yyyyMMdd"), new("missing", "add", "add", "10"), new("missing", "multiply", "multiply", "2"), new("missing", "active", "boolean"), new("missing", "condition", "conditional", "{\"equals\":\"x\",\"then\":\"a\",\"else\":\"b\"}")]);
    }

    [Fact]
    public void ObjectSourceAndOversizedConfigurationAreRejected()
    {
        Assert.Throws<ArgumentException>(() => engine.Map(new JsonObject { ["source"] = new JsonObject() }, [new("source", "result", "conditional", "{\"equals\":\"{}\",\"then\":\"a\",\"else\":\"b\"}")]));
        Assert.Throws<ArgumentException>(() => engine.ValidateRules([new("source", "result", "conditional", new string ('x', 100001))]));
    }

    [Fact]
    public void RequiredConcatenationValidatesResult()
    {
        var output = engine.Map(new JsonObject { ["a"] = "Hello", ["b"] = "World" }, [new("a,b", "result", "concat", " ", true)]);
        Assert.Equal("Hello World", output["result"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("number", null)]
    [InlineData("add", "2")]
    [InlineData("multiply", "2")]
    public void NumericSourceRejectsGroupingAndCommaDecimal(string operation, string? operand) => Assert.Throws<ArgumentException>(() => Map("1,25", operation, operand));
    [Fact]
    public void ArithmeticIsInvariantUnderTurkishCulture()
    {
        var original = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
            Assert.Equal(3.75m, Map("1.25", "add", "2.5")!.GetValue<decimal>());
            Assert.Throws<ArgumentException>(() => Map("1.25", "add", "2,5"));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = original;
        }
    }
    [Theory]
    [InlineData("10:15:00")]
    [InlineData("November 26")]
    [InlineData("11/26")]
    public void IncompleteCalendarDateCannotDependOnReplayDate(string input) => Assert.Throws<ArgumentException>(() => Map(input,"date","O"));
    [Theory]
    [InlineData("20261126")]
    [InlineData("26.11.2026")]
    [InlineData("2026-11-26")]
    [InlineData("2026-11-26T10:15:00Z")]
    [InlineData("2026-11-26T10:15:00.1234567+03:00")]
    public void CompleteWhitelistedDateInputsAreAccepted(string input) => Assert.Equal("20261126",Map(input,"date","yyyyMMdd")!.GetValue<string>());}
