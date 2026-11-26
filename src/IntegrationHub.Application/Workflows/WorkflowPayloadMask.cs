using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace IntegrationHub.Application.Workflows;

public static class WorkflowPayloadMask
{
    private static readonly Regex Sensitive = new("password|passwd|secret|token|authorization|api.?key|credential|ssn|card.?number|email|phone", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    public static string? Mask(string? payload, int limit = 2_000_000)
        => MaskCore(payload, Math.Clamp(limit, 0, 2_000_000), 0);
    private static string? MaskCore(string? payload, int limit, int embeddedDepth)
    {
        if (payload is null) return null;
        if (payload.Length > 2_000_000) return "[payload exceeds inspection limit]";
        string result; var changed = false;
        try
        {
            var value = JsonNode.Parse(payload, documentOptions: new JsonDocumentOptions { MaxDepth = 64 });
            JsonNode? Walk(JsonNode? node)
            {
                if (node is JsonObject obj) foreach (var key in obj.Select(x => x.Key).ToArray())
                {
                    if (Sensitive.IsMatch(key)) { obj[key] = "[redacted]"; changed = true; }
                    else { var child = obj[key]; var replacement = Walk(child); if (!ReferenceEquals(child, replacement)) obj[key] = replacement; }
                }
                else if (node is JsonArray array) for (var i = 0; i < array.Count; i++) { var child = array[i]; var replacement = Walk(child); if (!ReferenceEquals(child, replacement)) array[i] = replacement; }
                else if (node is JsonValue scalar && scalar.TryGetValue<string>(out var text))
                {
                    var trimmed = text.AsSpan().TrimStart();
                    if (trimmed.StartsWith("{") || trimmed.StartsWith("[") || trimmed.StartsWith("<"))
                    {
                        var inspected = embeddedDepth >= 4 ? "[redacted nested payload]" : MaskCore(text, 2_000_000, embeddedDepth + 1);
                        if (inspected != text) { changed = true; return JsonValue.Create(inspected); }
                    }
                }
                return node;
            }
            value = Walk(value); result = changed ? value?.ToJsonString() ?? "null" : payload;
        }
        catch (JsonException)
        {
            try
            {
                var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 2_000_000 };
                using (var scan = XmlReader.Create(new StringReader(payload), settings)) while (scan.Read()) if (scan.Depth > 64) throw new XmlException("Inspection depth limit.");
                using var reader = XmlReader.Create(new StringReader(payload), settings);
                var doc = XDocument.Load(reader);
                foreach (var element in doc.Descendants().ToArray())
                {
                    if (Sensitive.IsMatch(element.Name.LocalName)) { element.Value = "[redacted]"; changed = true; }
                    else if (!element.HasElements && element.Value.TrimStart() is { } text && (text.StartsWith('{') || text.StartsWith('[') || text.StartsWith('<')))
                    {
                        var inspected = embeddedDepth >= 4 ? "[redacted nested payload]" : MaskCore(element.Value, 2_000_000, embeddedDepth + 1);
                        if (inspected != element.Value) { element.Value = inspected!; changed = true; }
                    }
                    foreach (var attr in element.Attributes()) if (!attr.IsNamespaceDeclaration && Sensitive.IsMatch(attr.Name.LocalName)) { attr.Value = "[redacted]"; changed = true; }
                }
                result = changed ? doc.ToString(SaveOptions.DisableFormatting) : payload;
            }
            catch (XmlException)
            {
                var text = payload.AsSpan().TrimStart();
                var structured = text.StartsWith("{") || text.StartsWith("[") || text.StartsWith("<");
                result = structured || Sensitive.IsMatch(payload) ? "[redacted unstructured payload]" : payload;
            }
        }
        return result[..Math.Min(limit, result.Length)];
    }
}
