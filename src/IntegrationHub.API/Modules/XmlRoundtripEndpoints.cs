using IntegrationHub.Application.XmlRoundtrip;

namespace IntegrationHub.API.Modules;

public static class XmlRoundtripEndpoints
{
    public static void MapXmlRoundtripEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/xml").RequireAuthorization("Operate").RequireRateLimiting("api");
        group.MapPost("/parse", (XmlParseRequest request) =>
        {
            var document = XmlInfosetCodec.Parse(request.Payload);
            return Parsed(document);
        });
        group.MapPost("/parse-bytes", (XmlBytesRequest request) =>
        {
            if (request.Base64 is null || request.Base64.Length > (XmlInfosetCodec.MaxBytes + 2) / 3 * 4) return Results.BadRequest(new { error = "XML base64 input exceeds 1 MiB decoded." });
            var document = XmlInfosetCodec.ParseBytes(Convert.FromBase64String(request.Base64));
            return Parsed(document);
        });
        group.MapPost("/serialize", (XmlSerializeRequest request) =>
        {
            var xml = XmlInfosetCodec.Serialize(request.Document);
            var bytes = XmlInfosetCodec.SerializeBytes(request.Document);
            return Results.Ok(new { xml, base64 = Convert.ToBase64String(bytes), encoding = request.Document.ByteEncoding ?? request.Document.Declaration?.Encoding ?? "UTF-8" });
        });
    }

    static IResult Parsed(XmlInfosetDocument document)
    {
        var xml = XmlInfosetCodec.Serialize(document);
        var bytes = XmlInfosetCodec.SerializeBytes(document);
        return Results.Ok(new { document, xml, byteLength = bytes.Length, encoding = document.ByteEncoding ?? document.Declaration?.Encoding ?? "UTF-8", limitations = XmlInfosetCodec.Limitations });
    }

    public sealed record XmlParseRequest(string Payload);
    public sealed record XmlBytesRequest(string Base64);
    public sealed record XmlSerializeRequest(XmlInfosetDocument Document);
}
