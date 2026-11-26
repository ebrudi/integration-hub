using IntegrationHub.Application.Protocols;

namespace IntegrationHub.UnitTests;

public class ProtocolTests
{
    [Theory]
    [InlineData("../secret")][InlineData("/etc/passwd")][InlineData("file..csv")][InlineData("a\\b")][InlineData("a\r\nPASS hi")][InlineData("")]
    public void RejectsUnsafeFiles(string name)=>Assert.Throws<ArgumentException>(()=>ProtocolPolicy.FileName(name));
    [Fact]
    public void NullHeaderAndQueryValuesAreRejected()
    {
        Assert.Throws<ArgumentException>(()=>ProtocolPolicy.Validate(new("GET",Headers:new(){{"Accept",null!}})));
        Assert.Throws<ArgumentException>(()=>ProtocolPolicy.Validate(new("GET",Query:new(){{"field",null!}})));
        Assert.Throws<ArgumentException>(()=>ProtocolPolicy.Validate(new("GET",Headers:new(){{"Accept","a"},{"accept","b"}})));
    }
    [Theory]
    [InlineData("Host")][InlineData("Authorization")][InlineData("Cookie")][InlineData("X-Forwarded-For")]
    public void CannotOverrideRoutingOrCredentials(string header)=>Assert.Throws<ArgumentException>(()=>ProtocolPolicy.Validate(new("GET",Headers:new(){{header,"anything"}})));
    [Fact]
    public void BoundsBodiesTimeoutRetriesAndNonIdempotentRetry()
    {
        Assert.Throws<ArgumentException>(()=>ProtocolPolicy.Validate(new("GET",TimeoutSeconds:11)));
        Assert.Throws<ArgumentException>(()=>ProtocolPolicy.Validate(new("GET",MaxAttempts:4)));
        Assert.Throws<ArgumentException>(()=>ProtocolPolicy.Validate(new("POST",MaxAttempts:2)));
        Assert.Throws<ArgumentException>(()=>ProtocolPolicy.Validate(new("GET",Body:new string('x',1_000_001))));
        Assert.Throws<ArgumentException>(()=>ProtocolPolicy.Validate(new("GET",Path:"http://example.com")));
        ProtocolPolicy.Validate(new("POST",Headers:new(){{"Idempotency-Key","synthetic-1"}},MaxAttempts:3));
    }
    [Theory]
    [InlineData(false)][InlineData(true)]
    public void SoapRequestEscapesPlainText(bool v12)
    {
        var text="<unsafe>& Unicode \u0130";var request=SoapCodec.Request("Echo",text,v12);var doc=SoapCodec.Read(request);
        Assert.Equal(text,doc.Root!.Value);Assert.Contains("&lt;unsafe&gt;",request);
        Assert.Equal(v12?SoapCodec.Soap12:SoapCodec.Soap11,doc.Root.Name.NamespaceName);
    }
    [Fact]
    public void SoapRejectsDtdDepthImportsAndUnknownOperation()
    {
        Assert.ThrowsAny<Exception>(()=>SoapCodec.Read("<!DOCTYPE a [<!ENTITY x SYSTEM 'file:///etc/passwd'>]><a>&x;</a>"));
        Assert.Throws<ArgumentException>(()=>SoapCodec.Read(string.Concat(Enumerable.Repeat("<a>",35))+string.Concat(Enumerable.Repeat("</a>",35))));
        Assert.Throws<ArgumentException>(()=>SoapCodec.Describe("<definitions xmlns='http://schemas.xmlsoap.org/wsdl/'><import location='http://example.com'/></definitions>"));
        Assert.Throws<ArgumentException>(()=>SoapCodec.Request("RunCode","x",false));
        Assert.Throws<ArgumentException>(()=>SoapCodec.Request("Echo",new string('&',300_000),false));
    }
}
