using System.Xml;
using System.Xml.Linq;

namespace IntegrationHub.Application.Protocols;

public static class SoapCodec
{
    public const string Soap11 = "http://schemas.xmlsoap.org/soap/envelope/";
    public const string Soap12 = "http://www.w3.org/2003/05/soap-envelope";
    public const string ServiceNamespace = "urn:integrationhub:synthetic";
    public static XDocument Read(string xml)
    {
        if (xml.Length > ProtocolPolicy.MaxBytes) throw new ArgumentException("XML exceeds 1 MB.");
        using var reader=XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null, MaxCharactersInDocument=ProtocolPolicy.MaxBytes, MaxCharactersFromEntities=0 });
        while(reader.Read()) if(reader.Depth>32) throw new ArgumentException("XML depth exceeds 32.");
        using var second=XmlReader.Create(new StringReader(xml), new XmlReaderSettings {DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=ProtocolPolicy.MaxBytes});
        return XDocument.Load(second,LoadOptions.PreserveWhitespace);
    }
    public static string Request(string operation,string? text,bool soap12)
    {
        if(operation is not ("Echo" or "Fault")) throw new ArgumentException("Unknown configured SOAP operation.");
        XNamespace s=soap12?Soap12:Soap11;XNamespace m=ServiceNamespace;
        if(text?.Length>ProtocolPolicy.MaxBytes)throw new ArgumentException("SOAP message exceeds bounds.");
        var xml=new XDocument(new XElement(s+"Envelope",new XAttribute(XNamespace.Xmlns+"s",s),new XElement(s+"Body",new XElement(m+operation,new XElement(m+"message",text??""))))).ToString(SaveOptions.DisableFormatting);
        if(System.Text.Encoding.UTF8.GetByteCount(xml)>ProtocolPolicy.MaxBytes)throw new ArgumentException("Generated SOAP request exceeds 1 MB.");
        return xml;
    }
    public static (string Body,SoapFault? Fault) Response(string xml,bool soap12)
    {
        var doc=Read(xml);XNamespace s=soap12?Soap12:Soap11;
        if(doc.Root?.Name!=s+"Envelope") throw new ArgumentException("Unexpected SOAP envelope namespace.");
        var body=doc.Root.Element(s+"Body")??throw new ArgumentException("SOAP Body missing.");
        var fault=body.Element(s+"Fault");
        if(fault is not null)
        {
            var code=soap12?fault.Element(s+"Code")?.Element(s+"Value")?.Value:fault.Element("faultcode")?.Value;
            var reason=soap12?fault.Element(s+"Reason")?.Element(s+"Text")?.Value:fault.Element("faultstring")?.Value;
            return(body.ToString(SaveOptions.DisableFormatting),new SoapFault(code??"Unknown",reason??"SOAP fault"));
        }
        return(body.Elements().SingleOrDefault()?.ToString(SaveOptions.DisableFormatting)??"",null);
    }
    public static SoapDescription Describe(string wsdl)
    {
        var doc=Read(wsdl);XNamespace w="http://schemas.xmlsoap.org/wsdl/";
        if(doc.Root?.Name!=w+"definitions" || doc.Descendants().Any(x=>x.Name.LocalName is "import" or "include" or "redefine")) throw new ArgumentException("Self-contained WSDL 1.1 required; imports are disabled.");
        var ops=doc.Descendants(w+"portType").Elements(w+"operation").Select(x=>x.Attribute("name")?.Value??"").Distinct().ToArray();
        if(ops.Length is <1 or >16 || ops.Any(x=>x is not ("Echo" or "Fault"))) throw new ArgumentException("WSDL operations exceed the configured synthetic profile.");
        return new(doc.Root.Attribute("targetNamespace")?.Value??"",ops.Select(x=>new SoapOperation(x,ServiceNamespace+"/"+x)).ToList(),wsdl);
    }
}
