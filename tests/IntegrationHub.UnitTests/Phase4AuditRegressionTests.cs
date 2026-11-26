using IntegrationHub.Application.Operations;

namespace IntegrationHub.UnitTests;
public class Phase4AuditRegressionTests
{
    [Theory] [InlineData("0 0 */1 * 1")] [InlineData("0 0 * * 1")]
    public void StarBasedDayFieldKeepsWeekdayRestriction(string cron)
    { Assert.Equal(DateTimeOffset.Parse("2026-11-30T00:00:00Z"), ScheduleClock.Next("Cron", cron, "UTC", DateTimeOffset.Parse("2026-11-24T01:00:00Z"))); }
    [Theory] [InlineData("wrong\n", false)] [InlineData("id\n", true)] [InlineData("\uFEFFid\r\n", true)]
    public void HeaderOnlyCsvStillValidatesRequiredColumn(string csv, bool expected)
    { Assert.Equal(expected, SchemaValidation.Validate("CSV", "{\"columns\":[{\"name\":\"id\",\"type\":\"string\",\"required\":true}]}", csv).Valid); }
    [Theory] [InlineData("{\"columns\":[],\"columns\":[{\"name\":\"id\",\"type\":\"string\"}]}")] [InlineData("{\"columns\":[{\"name\":\"other\",\"name\":\"id\",\"type\":\"string\"}]}")]
    public void DuplicateCsvDefinitionKeysRejected(string schema) => Assert.Throws<ArgumentException>(() => SchemaValidation.Definition("CSV", schema));
}
