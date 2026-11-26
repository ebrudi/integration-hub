using IntegrationHub.Application.Edi;

namespace IntegrationHub.API.Modules;

public static class EdiEndpoints
{
    public static void MapEdiEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/edi").RequireAuthorization().RequireRateLimiting("api");
        group.MapGet("/profiles", () => EdiCodec.SupportedProfiles);
        group.MapPost("/parse", (EdiParseRequest request) =>
        {
            if (request.Payload is null || request.OutputFormat is not ("JSON" or "XML")) return Results.BadRequest(new { error = "Payload and outputFormat JSON/XML required." });
            try { var document = EdiCodec.Parse(request.Payload); return Results.Ok(new { document, output = request.OutputFormat == "XML" ? EdiCodec.ToXml(document) : EdiCodec.ToJson(document), supportedProfiles = EdiCodec.SupportedProfiles }); }
            catch (Exception ex) when (ex is ArgumentException or FormatException) { return Results.BadRequest(new { error = ex.Message }); }
        }).RequireAuthorization("Operate");
        group.MapPost("/serialize", (EdiSerializeRequest request) =>
        {
            try { return Results.Ok(new { payload = EdiCodec.Serialize(request.Document) }); }
            catch (Exception ex) when (ex is ArgumentException or FormatException) { return Results.BadRequest(new { error = ex.Message }); }
        }).RequireAuthorization("Operate");
    }
    public sealed record EdiParseRequest(string Payload, string OutputFormat = "JSON");
    public sealed record EdiSerializeRequest(EdiDocument Document);
}
