using IntegrationHub.Application.Edi;
using System.Text.Json;
using System.Xml.Linq;

namespace IntegrationHub.UnitTests;

public class EdiCodecTests
{
    const string Edifact = "UNB+UNOC:3+SYNTHETICBUYER+SYNTHETICSUPPLIER+261126:0900+DEMO1'UNH+1+ORDERS:D:96A:UN'BGM+220+DEMO-1001+9'DTM+137:20261126:102'NAD+BY+SYNBUYER::92'NAD+SU+SYNSUPPLIER::92'LIN+1++DEMO-TEAL-01:SA'QTY+21:2'UNS+S'UNT+9+1'UNZ+1+DEMO1'";
    const string X12 = "ISA*00*          *00*          *ZZ*SYNBUYER       *ZZ*SYNSUPPLIER    *261126*0900*U*00401*000000001*0*T*:~GS*PO*SYNBUYER*SYNSUPPLIER*20261126*0900*1*X*004010~ST*850*0001~BEG*00*SA*DEMO-1001**20261126~PO1*1*2*EA*125.50**SK*DEMO-TEAL-01~CTT*1~SE*5*0001~GE*1*1~IEA*1*000000001~";

    [Theory]
    [InlineData(Edifact, "EDIFACT", 11)]
    [InlineData(X12, "X12", 9)]
    public void ParsesSyntheticProfilesAndRoundTrips(string input, string standard, int count)
    {
        var d = EdiCodec.Parse(input);
        Assert.Equal(standard, d.Standard);
        Assert.Equal(count, d.Segments.Count);
        var again = EdiCodec.Parse(EdiCodec.Serialize(d));
        Assert.Equal(EdiCodec.ToJson(d), EdiCodec.ToJson(again));
        Assert.Equal("edi", XElement.Parse(EdiCodec.ToXml(d)).Name.LocalName);
        Assert.Equal(standard, JsonDocument.Parse(EdiCodec.ToJson(d)).RootElement.GetProperty("standard").GetString());
    }

    [Fact]
    public void EdifactReleasePreservesEscapedSeparatorsAndEmptyComponents()
    {
        var d = EdiCodec.Parse(Edifact.Replace("DEMO-1001", "SYN?+?:?'??"));
        Assert.Equal("SYN+:'?", d.Segments[2].Elements[1][0]);
        Assert.Equal("", d.Segments[4].Elements[1][1]);
        Assert.Equal(EdiCodec.ToJson(d), EdiCodec.ToJson(EdiCodec.Parse(EdiCodec.Serialize(d))));
    }

    [Fact]
    public void DetectsCustomUnaAndX12Separators()
    {
        var edi = "UNA;*.! ~" + Edifact.Replace(':', ';').Replace('+', '*').Replace('?', '!').Replace('\'', '~');
        Assert.Equal('*', EdiCodec.Parse(edi).Separators.Element);
        Assert.Equal('|', EdiCodec.Parse(X12.Replace('*', '|').Replace(':', '>').Replace('~', '!')).Separators.Element);
    }

    [Theory]
    [InlineData("UNT+9+1", "UNT+8+1")]
    [InlineData("UNT+9+1", "UNT+9+2")]
    [InlineData("UNZ+1+DEMO1", "UNZ+2+DEMO1")]
    [InlineData("UNZ+1+DEMO1", "UNZ+1+WRONG")]
    [InlineData("ORDERS:D:96A:UN", "INVOIC:D:96A:UN")]
    [InlineData("20261126", "20260230")]
    [InlineData("QTY+21:2", "QTY+21:-2")]
    [InlineData("UNS+S", "UNS+D")]
    [InlineData("NAD+BY", "ZZZ+BY")]
    public void RejectsEdifactEnvelopeAndProfileFailures(string oldValue, string newValue) => Assert.Throws<FormatException>(() => EdiCodec.Parse(Edifact.Replace(oldValue, newValue)));

    [Theory]
    [InlineData("SE*5*0001", "SE*4*0001")]
    [InlineData("SE*5*0001", "SE*5*0002")]
    [InlineData("GE*1*1", "GE*2*1")]
    [InlineData("GE*1*1", "GE*1*2")]
    [InlineData("IEA*1*000000001", "IEA*2*000000001")]
    [InlineData("IEA*1*000000001", "IEA*1*000000002")]
    [InlineData("CTT*1", "CTT*2")]
    [InlineData("004010", "005010")]
    [InlineData("ST*850", "ST*810")]
    [InlineData("125.50", "-1")]
    [InlineData("BEG*00*SA", "BEG*99*SA")]
    [InlineData("SYNBUYER       ", "SYNBUYER")]
    public void RejectsX12EnvelopeAndProfileFailures(string oldValue, string newValue) => Assert.Throws<FormatException>(() => EdiCodec.Parse(X12.Replace(oldValue, newValue)));

    [Theory]
    [InlineData("")]
    [InlineData("UNB+")]
    [InlineData("ISA*")]
    [InlineData("UNA:+.?'")]
    public void RejectsMalformedInputs(string value) => Assert.Throws<FormatException>(() => EdiCodec.Parse(value));

    [Fact]
    public void RejectsMissingTerminatorBadReleaseAndEmbeddedNewline()
    {
        Assert.Throws<FormatException>(() => EdiCodec.Parse(Edifact[..^1]));
        Assert.Throws<FormatException>(() => EdiCodec.Parse(Edifact.Replace("DEMO-1001", "DEMO?X")));
        Assert.Throws<FormatException>(() => EdiCodec.Parse(Edifact.Replace("DEMO-1001", "DEMO\n1001")));
    }

    [Fact]
    public void EnforcesBytesSegmentsElementsComponentsAndValueLimits()
    {
        Assert.Throws<ArgumentException>(() => EdiCodec.Parse(new string('a', EdiCodec.MaxBytes + 1)));
        Assert.Throws<ArgumentException>(() => EdiCodec.Parse(Edifact.Replace("DEMO-1001", new string('a', EdiCodec.MaxValueLength + 1))));
        Assert.Throws<ArgumentException>(() => EdiCodec.Parse("UNB+" + string.Join('+', Enumerable.Repeat("a", 101)) + "'"));
        Assert.Throws<ArgumentException>(() => EdiCodec.Parse("UNB+" + string.Join(':', Enumerable.Repeat("a", 33)) + "'"));
        Assert.Throws<ArgumentException>(() => EdiCodec.Parse(string.Concat(Enumerable.Repeat("UNB+A'", EdiCodec.MaxSegments + 1))));
    }

    [Fact]
    public void SerializerRejectsInjectedX12SeparatorsAndInvalidCounts()
    {
        var document = EdiCodec.Parse(X12);
        var segments = document.Segments.ToArray();
        segments[3] = new("BEG", new IReadOnlyList<string>[] { new[] { "00" }, new[] { "SA" }, new[] { "INJECT~SE*1" }, new[] { "" }, new[] { "20261126" } });
        Assert.Throws<FormatException>(() => EdiCodec.Serialize(document with { Segments = segments }));
        segments[3] = document.Segments[3];
        segments[^3] = new("SE", new IReadOnlyList<string>[] { new[] { "2" }, new[] { "0001" } });
        Assert.Throws<FormatException>(() => EdiCodec.Serialize(document with { Segments = segments }));
    }

    [Fact]
    public void StructuralJsonDeserializeRoundTripAndNullGuards()
    {
        var parsed = EdiCodec.Parse(Edifact);
        var decoded = JsonSerializer.Deserialize<EdiDocument>(EdiCodec.ToJson(parsed), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.Equal(EdiCodec.ToJson(parsed), EdiCodec.ToJson(EdiCodec.Parse(EdiCodec.Serialize(decoded!))));
        Assert.Throws<FormatException>(() => EdiCodec.Serialize(parsed with { Segments = null! }));
        Assert.Throws<FormatException>(() => EdiCodec.Serialize(parsed with { Profile = "INVOIC" }));
        Assert.Throws<FormatException>(() => EdiCodec.Serialize(parsed with { Segments = new EdiSegment[] { null! } }));
        Assert.Throws<FormatException>(() => EdiCodec.Serialize(parsed with { Separators = new('+', '+', '\'', '?') }));
    }

    [Theory]
    [InlineData("ISA", "IEA")]
    [InlineData("000000001", "AAAAAAAAA")]
    [InlineData("*0*T*", "*0*P*")]
    [InlineData("261126*0900", "261126*2500")]
    public void RejectsInvalidIsaContents(string oldValue, string newValue) => Assert.Throws<FormatException>(() => EdiCodec.Parse(X12.Replace(oldValue, newValue)));

    [Theory]
    [InlineData("UNB+UNOC:3+SYNTHETICBUYER", "UNB+UNOC:3+")]
    [InlineData("261126:0900", "261126:2500")]
    [InlineData("+DEMO1'UNH", "+'UNH")]
    [InlineData("UNH+1+", "UNH++")]
    public void RejectsInvalidUnbAndUnhContents(string oldValue, string newValue) => Assert.Throws<FormatException>(() => EdiCodec.Parse(Edifact.Replace(oldValue, newValue)));

    [Fact]
    public void EnvelopeScalarsCannotHideExtraCompositeComponents()
    {
        Assert.Throws<FormatException>(() => EdiCodec.Parse(Edifact.Replace("UNT+9+1", "UNT+9:99+1")));
        Assert.Throws<FormatException>(() => EdiCodec.Parse(Edifact.Replace("UNZ+1+DEMO1", "UNZ+1+DEMO1:OTHER")));
        Assert.Throws<FormatException>(() => EdiCodec.Parse(X12.Replace("GE*1*1", "GE*1*1:OTHER")));
    }

    [Fact]
    public void SyntheticRepositoryFixturesParse()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "IntegrationHub.slnx"))) directory = directory.Parent;
        Assert.NotNull(directory);
        foreach (var path in Directory.GetFiles(Path.Combine(directory.FullName, "samples", "edi"), "*.edi"))
        {
            var document = EdiCodec.Parse(File.ReadAllText(path));
            Assert.Contains(document.Profile, EdiCodec.SupportedProfiles);
        }
    }
}
