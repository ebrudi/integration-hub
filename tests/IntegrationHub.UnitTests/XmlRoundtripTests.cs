using IntegrationHub.Application.XmlRoundtrip;
using System.Text;
using System.Text.Json;
using System.Xml;

namespace IntegrationHub.UnitTests;

public class XmlRoundtripTests
{
    static string Model(XmlInfosetDocument document) => JsonSerializer.Serialize(document);

    [Theory]
    [InlineData("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><a:root xmlns:a=\"urn:a\" xmlns:b=\"urn:b\" b:id=\"42\"><a:item/><a:item></a:item><b:item>İstanbul 雪 😀</b:item></a:root>")]
    [InlineData("<r xmlns=\"urn:default\">before<b xml:lang=\"tr\">bold</b>after<![CDATA[<raw>&text]]><!--comment--><?process value?><empty xmlns=\"\"/></r>")]
    [InlineData("<?xml version='1.0'?><!--leading--><root plain='&quot;&amp;' xml:space='preserve'>  before <child> x </child> after  </root><?tail ok?>")]
    [InlineData("<root xmlns:a=\"urn:same\" xmlns:b=\"urn:same\"><a:item a:code=\"a\"/><b:item b:code=\"b\"/></root>")]
    public void PreservesOrderedXmlInfosetIncludingNamespacesPrefixesMixedAndEmptyContent(string payload)
    {
        var document = XmlInfosetCodec.Parse(payload);
        var restored = JsonSerializer.Deserialize<XmlInfosetDocument>(Model(document))!;
        var output = XmlInfosetCodec.Serialize(restored);
        Assert.Equal(Model(document), Model(XmlInfosetCodec.Parse(output)));
    }

    [Fact]
    public void KeepsRepeatedElementOrderAndDistinctEmptyElementStyles()
    {
        var document = XmlInfosetCodec.Parse("<r><i/><i></i><i>3</i></r>");
        var children = document.Nodes.Single().Children!;
        Assert.True(children[0].EmptyElement); Assert.False(children[1].EmptyElement);
        Assert.Equal("3", children[2].Children!.Single().Value);
        Assert.Contains("</i>", XmlInfosetCodec.Serialize(document));
    }

    [Theory]
    [InlineData("UTF-8", false)]
    [InlineData("UTF-8", true)]
    [InlineData("UTF-16LE", true)]
    [InlineData("UTF-16BE", true)]
    [InlineData("UTF-16LE", false)]
    [InlineData("UTF-16BE", false)]
    public void ByteRoundtripPreservesDeclaredEncodingEndianAndBom(string name, bool bom)
    {
        Encoding encoding = name switch { "UTF-16LE" => new UnicodeEncoding(false, bom, true), "UTF-16BE" => new UnicodeEncoding(true, bom, true), _ => new UTF8Encoding(bom, true) };
        var xml = $"<?xml version=\"1.0\" encoding=\"{name}\"?><r>İ 雪 😀</r>";
        var input = encoding.GetPreamble().Concat(encoding.GetBytes(xml)).ToArray();
        var document = XmlInfosetCodec.ParseBytes(input);
        Assert.Equal(name, document.ByteEncoding); Assert.Equal(bom, document.ByteOrderMark);
        var output = XmlInfosetCodec.SerializeBytes(document);
        Assert.Equal(Model(document), Model(XmlInfosetCodec.ParseBytes(output)));
        Assert.Equal(input, output);
    }

    [Fact]
    public void GenericUtf16DeclarationPreservesBigEndianBytes()
    {
        var encoding = new UnicodeEncoding(true, true, true);
        var xml = "<?xml version=\"1.0\" encoding=\"UTF-16\"?><r>雪</r>";
        var input = encoding.GetPreamble().Concat(encoding.GetBytes(xml)).ToArray();
        var document = XmlInfosetCodec.ParseBytes(input);
        Assert.Equal("UTF-16BE", document.ByteEncoding);
        Assert.Equal(input, XmlInfosetCodec.SerializeBytes(document));
    }

    [Theory]
    [InlineData("<!DOCTYPE r [<!ENTITY x 'unsafe'>]><r>&x;</r>")]
    [InlineData("<!DOCTYPE r SYSTEM 'http://127.0.0.1:9/schema'><r/>")]
    [InlineData("<a:r xmlns:a='urn:a' a:id='1' a:id='2'/>")]
    [InlineData("<a:r/>")]
    [InlineData("<r/><r/>")]
    [InlineData("<r>\u0000</r>")]
    public void RejectsUnsafeOrMalformedXml(string payload) => Assert.Throws<XmlException>(() => XmlInfosetCodec.Parse(payload));

    [Theory]
    [InlineData("<?xml version=\"1.0\" encoding=\"ISO-8859-1\"?><r/>")]
    [InlineData("<?xml version=\"1.0\" encoding=\"UTF-32\"?><r/>")]
    public void UnsupportedEncodingFailsExplicitly(string payload) => Assert.Throws<FormatException>(() => XmlInfosetCodec.Parse(payload));

    [Fact]
    public void LimitsInputDepthNodesAttributesAndModelExpansion()
    {
        Assert.Throws<ArgumentException>(() => XmlInfosetCodec.Parse("<r>" + new string('x', XmlInfosetCodec.MaxBytes) + "</r>"));
        Assert.Throws<ArgumentException>(() => XmlInfosetCodec.Parse(string.Concat(Enumerable.Repeat("<r>", 66)) + string.Concat(Enumerable.Repeat("</r>", 66))));
        Assert.Throws<ArgumentException>(() => XmlInfosetCodec.Parse("<r>" + string.Concat(Enumerable.Repeat("<i/>", XmlInfosetCodec.MaxNodes)) + "</r>"));
        Assert.Throws<ArgumentException>(() => XmlInfosetCodec.Parse("<r " + string.Join(' ', Enumerable.Range(0, 129).Select(x => $"a{x}='x'")) + "/>"));
        var model = XmlInfosetCodec.Parse("<r/>");
        Assert.Throws<ArgumentException>(() => XmlInfosetCodec.Serialize(model with { Nodes = new[] { model.Nodes[0] with { EmptyElement = false, Children = new[] { new XmlInfosetNode("text", Value: new string('x', XmlInfosetCodec.MaxBytes + 1)) } } } }));
    }

    [Fact]
    public void InvalidEditedModelsCannotInjectDtdNamesDeclarationsOrNamespaceMismatches()
    {
        var document = XmlInfosetCodec.Parse("<a:r xmlns:a='urn:a'/>");
        var root = document.Nodes.Single();
        Assert.Throws<FormatException>(() => XmlInfosetCodec.Serialize(document with { Version = "unknown" }));
        Assert.Throws<FormatException>(() => XmlInfosetCodec.Serialize(document with { Nodes = new[] { new XmlInfosetNode("doctype", Value: "SYSTEM 'http://127.0.0.1'") } }));
        Assert.Throws<FormatException>(() => XmlInfosetCodec.Serialize(document with { Nodes = new[] { root with { NamespaceUri = "urn:other" } } }));
        Assert.Throws<XmlException>(() => XmlInfosetCodec.Serialize(document with { Nodes = new[] { root with { LocalName = "bad><name" } } }));
        Assert.Throws<FormatException>(() => XmlInfosetCodec.Serialize(document with { Declaration = new("1.0", "UTF-8\" malicious=\"true") }));
        Assert.Throws<FormatException>(() => XmlInfosetCodec.Serialize(document with { Nodes = new[] { new XmlInfosetNode("pi", LocalName: "xml", Value: "version='1.0'"), root } }));
    }

    [Fact]
    public void LineEndingAndReferenceLexicalLimitsAreExplicitRatherThanClaimingByteLosslessness()
    {
        var document = XmlInfosetCodec.Parse("<r a='one&#xA;two'>a\r\nb&#65;</r>");
        Assert.Equal("a\nbA", document.Nodes[0].Children!.Single().Value);
        Assert.NotEqual("<r a='one&#xA;two'>a\r\nb&#65;</r>", XmlInfosetCodec.Serialize(document));
        Assert.Equal(Model(document), Model(XmlInfosetCodec.Parse(XmlInfosetCodec.Serialize(document))));
        Assert.Contains(XmlInfosetCodec.Limitations, x => x.Contains("normalizes"));
    }
}
