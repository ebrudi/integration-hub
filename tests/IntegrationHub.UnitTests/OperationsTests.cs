using IntegrationHub.Application.Operations;

namespace IntegrationHub.UnitTests;

public class OperationsTests
{
    [Fact] public void EnumUsesDecodedScalarValues()
    {
        Assert.True(SchemaValidation.Validate("JSON", "{\"enum\":[\"\\u0041\"]}", "\"A\"").Valid);
        Assert.True(SchemaValidation.Validate("JSON", "{\"enum\":[1]}", "1.0").Valid);
        Assert.False(SchemaValidation.Validate("JSON", "{\"enum\":[1]}", "\"1\"").Valid);
    }
    [Fact] public void CronResolvesTimezoneAndMinuteBoundary()
    {
        var after = DateTimeOffset.Parse("2026-11-26T07:00:30Z");
        Assert.Equal(DateTimeOffset.Parse("2026-11-26T07:15:00Z"), ScheduleClock.Next("Cron", "*/15 10 * * *", "Europe/Istanbul", after));
        Assert.Equal(after.AddSeconds(60), ScheduleClock.Next("Interval", "60", "UTC", after));
        Assert.Equal(DateTimeOffset.Parse("2026-11-26T07:15:00Z"), ScheduleClock.Next("Cron", "5/10 * * * *", "UTC", DateTimeOffset.Parse("2026-11-26T07:06:00Z")));
    }
    [Theory] [InlineData("* * * *")] [InlineData("* 25 * * *")] [InlineData("0 0 30 2 *")] [InlineData("0 0 * * 7")] [InlineData("*/0 * * * *")]
    public void InvalidCronRejected(string expression) => Assert.Throws<ArgumentException>(() => ScheduleClock.Next("Cron", expression, "UTC", DateTimeOffset.Parse("2026-01-01Z")));
    [Fact] public void DstSpringGapDoesNotInventLocalInstant() => Assert.Equal(DateTimeOffset.Parse("2026-03-30T00:30:00Z"), ScheduleClock.Next("Cron", "30 2 * * *", "Europe/Berlin", DateTimeOffset.Parse("2026-03-29T00:00:00Z")));
    [Fact] public void JsonSchemaReportsActualFieldErrors()
    {
        const string schema = """{"type":"object","required":["id"],"properties":{"id":{"type":"string","minLength":2},"qty":{"type":"integer","minimum":1}},"additionalProperties":false}""";
        Assert.True(SchemaValidation.Validate("JSON", schema, """{"id":"OK","qty":2}""").Valid);
        var result = SchemaValidation.Validate("JSON", schema, """{"id":"x","qty":0.5,"other":1}""");
        Assert.False(result.Valid); Assert.Equal(3, result.Errors.Count);
    }
    [Theory] [InlineData("""{"$ref":"http://example.invalid"}""")] [InlineData("""{"type":"object","type":"string"}""")] [InlineData("""{"pattern":"(a+)+"}""")]
    public void UnsupportedAndDuplicateKeywordsFailClosed(string schema) => Assert.Throws<ArgumentException>(() => SchemaValidation.Definition("JSON", schema));
    [Fact] public void SafeXsdValidatesAndProhibitsNetworkImports()
    {
        const string schema = """<xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema"><xs:element name="qty" type="xs:int"/></xs:schema>""";
        Assert.True(SchemaValidation.Validate("XSD", schema, "<qty>3</qty>").Valid);
        Assert.False(SchemaValidation.Validate("XSD", schema, "<qty>bad</qty>").Valid);
        Assert.Throws<ArgumentException>(() => SchemaValidation.Definition("XSD", """<xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema"><xs:import schemaLocation="http://example.invalid/a"/></xs:schema>"""));
        Assert.False(SchemaValidation.Validate("XSD", schema, "<!DOCTYPE qty [<!ENTITY x SYSTEM 'file:///etc/passwd'>]><qty>&x;</qty>").Valid);
        Assert.Throws<ArgumentException>(() => SchemaValidation.Definition("XSD", """<xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema"><xs:simpleType name="unsafe"><xs:restriction base="xs:string"><xs:pattern value="(a+)+"/></xs:restriction></xs:simpleType></xs:schema>"""));
    }
    [Fact] public void CsvTypesAndRequiredValuesAreChecked()
    {
        const string schema = """{"columns":[{"name":"id","type":"string","required":true},{"name":"qty","type":"number"}]}""";
        Assert.True(SchemaValidation.Validate("CSV", schema, "id,qty\na,2.5").Valid);
        Assert.False(SchemaValidation.Validate("CSV", schema, "id,qty\n,bad").Valid);
    }
}
