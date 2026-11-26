using IntegrationHub.Application;
using IntegrationHub.Application.Edi;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;

namespace IntegrationHub.UnitTests;

public class EdiPhase3Tests
{
    public static IEnumerable<object[]> Profiles => EdiSamples.All.Select(x => new object[] { x.Profile, x.Payload });

    [Theory]
    [MemberData(nameof(Profiles))]
    public void EightSyntheticProfilesHaveValidatedJsonXmlAndStructuralRoundTrips(string profile, string payload)
    {
        var document = EdiCodec.Parse(payload);
        Assert.Equal(profile, document.Profile);
        Assert.Contains(profile, EdiCodec.SupportedProfiles);
        var json = EdiCodec.ToJson(document);
        var structure = JsonSerializer.Deserialize<EdiDocument>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        var encoded = EdiCodec.Serialize(structure!);
        Assert.Equal(json, EdiCodec.ToJson(EdiCodec.Parse(encoded)));
        var xml = XElement.Parse(EdiCodec.ToXml(document));
        Assert.Equal(profile, (string?)xml.Attribute("profile"));
        Assert.Equal(document.Segments.Count, xml.Elements("segment").Count());
    }

    [Theory]
    [MemberData(nameof(Profiles))]
    public void EveryProfileRejectsEnvelopeCountCorruptionAndAnInjectedBodySegment(string profile, string payload)
    {
        var document = EdiCodec.Parse(payload);
        Assert.Equal(profile, document.Profile);
        var segments = document.Segments.ToArray();
        int tail = document.Standard == "EDIFACT" ? segments.Length - 2 : segments.Length - 3;
        var values = segments[tail].Elements.ToArray(); values[0] = new[] { "99999" };
        segments[tail] = segments[tail] with { Elements = values };
        Assert.Throws<FormatException>(() => EdiCodec.Serialize(document with { Segments = segments }));
        segments = document.Segments.ToArray();
        int first = document.Standard == "EDIFACT" ? 2 : 3;
        segments[first] = segments[first] with { Tag = "ZZZ" };
        Assert.Throws<FormatException>(() => EdiCodec.Serialize(document with { Segments = segments }));
    }

    [Theory]
    [InlineData("INVOIC", "MOA+39:251.00", "MOA+39:250.99")]
    [InlineData("INVOIC", "QTY+47:2", "QTY+21:2")]
    [InlineData("INVOIC", "QTY+47:2", "QTY+47:0")]
    [InlineData("INVOIC", "MOA+203:251.00", "MOA+203:-1")]
    [InlineData("DESADV", "CPS+1", "CPS+2")]
    [InlineData("DESADV", "QTY+12:2", "QTY+21:2")]
    [InlineData("ORDRSP", "BGM+231", "BGM+220")]
    [InlineData("ORDRSP", "+29'", "+9'")]
    [InlineData("810", "TDS*25100", "TDS*25101")]
    [InlineData("810", "20261126*INV", "20260230*INV")]
    [InlineData("810", "IT1*1*2", "IT1*2*2")]
    [InlineData("856", "HL*3*2*I", "HL*3*1*I")]
    [InlineData("856", "CTT*3", "CTT*2")]
    [InlineData("856", "SN1**2*EA", "SN1**-2*EA")]
    [InlineData("997", "AK9*A*1*1*1", "AK9*A*1*1*0")]
    [InlineData("997", "AK5*A", "AK5*X")]
    [InlineData("997", "AK2*850", "AK2*810")]
    public void AdditionalProfilesEnforceTheirDeclaredElements(string type, string before, string after)
    {
        var sample = EdiSamples.All.Single(x => x.Profile.StartsWith(type + "-", StringComparison.Ordinal)).Payload;
        Assert.Contains(before, sample);
        Assert.Throws<FormatException>(() => EdiCodec.Parse(sample.Replace(before, after)));
    }

    [Fact]
    public void RejectedAcknowledgmentUsesZeroAcceptedCount()
    {
        var sample = EdiSamples.All.Single(x => x.Profile.StartsWith("997-")).Payload.Replace("AK5*A", "AK5*R").Replace("AK9*A*1*1*1", "AK9*R*1*1*0");
        Assert.Equal("997-004010-synthetic-v1", EdiCodec.Parse(sample).Profile);
    }

    [Fact]
    public void EdiStructuralFieldsUseTheRealBoundedMappingEngine()
    {
        var edi = EdiCodec.Parse(EdiSamples.All[0].Payload);
        var engine = new TransformationEngine();
        var output = JsonNode.Parse(engine.Transform(EdiCodec.ToJson(edi), "JSON", "JSON", new[]
        {
            new MappingRule("segments.2.elements.1.0", "orderId", Required: true),
            new MappingRule("segments.7.elements.0.1", "quantity", "number", Required: true)
        }));
        Assert.Equal("DEMO-1001", output!["orderId"]!.GetValue<string>());
        Assert.Equal(2m, output["quantity"]!.GetValue<decimal>());
    }

    [Fact]
    public void EightSamplesAndProfilesAreUniqueAndDoNotClaimProductionStandards()
    {
        Assert.Equal(8, EdiCodec.SupportedProfiles.Count);
        Assert.Equal(8, EdiSamples.All.Select(x => x.Profile).Distinct().Count());
        Assert.All(EdiCodec.SupportedProfiles, x => Assert.EndsWith("-synthetic-v1", x));
    }

    [Fact]
    public void OriginalPurchaseOrderProfilesRetainTheirDeclaredBoundedBusinessFieldCompatibility()
    {
        var orders = EdiSamples.All[0].Payload.Replace("BGM+220+DEMO-1001+9", "BGM+220+DEMO-1001+9+OPTIONAL").Replace("NAD+BY+SYNBUYER::92", "NAD+BY+SYNBUYER::92+OPTIONAL");
        Assert.Equal("ORDERS-D96A-synthetic-v1", EdiCodec.Parse(orders).Profile);
        var purchase = EdiSamples.All[4].Payload.Replace("BEG*00*SA*DEMO-1001**20261126", "BEG*00*SA*DEMO-1001*RELEASE*20261126*OPTIONAL").Replace("PO1*1*2*EA*125.50**SK*DEMO-TEAL-01", "PO1*1*2*EA*125.50**SK*DEMO-TEAL-01*OPTIONAL");
        Assert.Equal("850-004010-synthetic-v1", EdiCodec.Parse(purchase).Profile);
    }
}
