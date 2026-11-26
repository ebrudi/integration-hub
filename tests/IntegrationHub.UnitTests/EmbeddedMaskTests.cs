using System.Text.Json;
using IntegrationHub.Application.Workflows;

namespace IntegrationHub.UnitTests;
public class EmbeddedMaskTests
{
    [Theory] [InlineData("{\"password\":\"synthetic-sensitive\"}")] [InlineData("{\"\\u0070assword\":\"synthetic-sensitive\"}")] [InlineData("<root><password>synthetic-sensitive</password></root>")]
    public void StructuredEchoBodyCannotBypassMasking(string body)
    {
        var wrapped = JsonSerializer.Serialize(new { body }); var masked = WorkflowPayloadMask.Mask(wrapped)!;
        Assert.DoesNotContain("synthetic-sensitive", masked); Assert.Contains("redacted", masked);
    }
    [Fact] public void BenignEmbeddedPayloadRetainsFormatting()
    { var body = JsonSerializer.Serialize(new { body = "{\"order\": 1}" }); Assert.Equal(body, WorkflowPayloadMask.Mask(body)); }
    [Fact] public void SoapMessageNestedJsonIsInspected()
    { Assert.DoesNotContain("synthetic-sensitive", WorkflowPayloadMask.Mask("<EchoResponse><message>{\"password\":\"synthetic-sensitive\"}</message></EchoResponse>")); }
}
