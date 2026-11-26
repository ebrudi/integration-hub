using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using IntegrationHub.Application.Edi;

namespace IntegrationHub.Application.Operations;

public sealed record SchemaCheck(bool Valid, IReadOnlyList<string> Errors);

/// <summary>A declared bounded subset, not a general JSON Schema implementation.</summary>
public static class SchemaValidation
{
    public static void Definition(string kind, string definition)
    {
        try { CheckDefinition(kind, definition); }
        catch (Exception ex) when (ex is JsonException or XmlException or XmlSchemaException or InvalidOperationException or KeyNotFoundException)
        { throw new ArgumentException("Invalid schema definition: " + ex.Message[..Math.Min(ex.Message.Length, 250)]); }
    }
    private static void CheckDefinition(string kind, string definition)
    {
        if (definition is null || definition.Length is < 1 or > 64_000 || definition.Contains('\0')) throw new ArgumentException("Schema definition must be 1..64000 characters without NUL.");
        switch (kind)
        {
            case "JSON": using (var schema = JsonDocument.Parse(definition, new() { MaxDepth = 32 })) { var budget = 0; CheckJsonDefinition(schema.RootElement, 0, ref budget); } break;
            case "XSD": _ = Compile(definition); break;
            case "CSV": _ = Columns(definition); break;
            case "EDI": if (!EdiCodec.SupportedProfiles.Contains(definition)) throw new ArgumentException("Unknown supported EDI profile."); break;
            default: throw new ArgumentException("Schema kind must be JSON, XSD, CSV or EDI.");
        }
    }
    public static SchemaCheck Validate(string kind, string definition, string payload)
    {
        var errors = new List<string>();
        try
        {
            Definition(kind, definition);
            if (payload is null || payload.Length > TransformationEngine.MaxCharacters) throw new ArgumentException("Schema payload maximum 1 MB.");
            switch (kind)
            {
                case "JSON":
                    using (var schema = JsonDocument.Parse(definition))
                    using (var data = JsonDocument.Parse(payload, new() { MaxDepth = 32 })) { var budget = 0; CheckJson(data.RootElement, schema.RootElement, "$", errors, ref budget); } break;
                case "XSD":
                    var settings = SafeXml(); settings.ValidationType = ValidationType.Schema; settings.Schemas = Compile(definition);
                    settings.ValidationEventHandler += (_, e) => { if (errors.Count < 50) errors.Add(e.Message.Length > 300 ? e.Message[..300] : e.Message); };
                    using (var reader = XmlReader.Create(new StringReader(payload), settings)) { while (reader.Read()) { if (reader.Depth > 64) throw new ArgumentException("XML depth exceeds 64."); } } break;
                case "CSV":
                    var columns = Columns(definition);
                    var csv = new TransformationEngine().ParseCsvWithHeaders(payload);
                    foreach (var column in columns) if (!csv.Headers.Contains(column.Name, StringComparer.Ordinal)) Add(errors, $"header.{column.Name}: column missing.");
                    using (var data = JsonDocument.Parse(csv.Rows.ToJsonString()))
                    {
                        if (data.RootElement.GetArrayLength() > 10000) throw new ArgumentException("CSV maximum 10000 rows.");
                        var index = 0;
                        foreach (var row in data.RootElement.EnumerateArray())
                        {
                            foreach (var column in columns)
                            {
                                if (!row.TryGetProperty(column.Name, out var value)) { Add(errors, $"row[{index}].{column.Name}: column missing."); continue; }
                                var text = value.GetString()!;
                                if (column.Required && text.Length == 0) Add(errors, $"row[{index}].{column.Name}: required value.");
                                if (text.Length > 0 && column.Type == "number" && !decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _)) Add(errors, $"row[{index}].{column.Name}: number required.");
                                if (text.Length > 0 && column.Type == "boolean" && !bool.TryParse(text, out _)) Add(errors, $"row[{index}].{column.Name}: boolean required.");
                            }
                            if (++index > 10000) break;
                        }
                    } break;
                case "EDI": if (EdiCodec.Parse(payload).Profile != definition) Add(errors, "EDI profile mismatch."); break;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or JsonException or XmlException or XmlSchemaException or FormatException or InvalidOperationException)
        { Add(errors, ex.Message.Length > 300 ? ex.Message[..300] : ex.Message); }
        return new(errors.Count == 0, errors);
    }
    private static void Add(List<string> errors, string message) { if (errors.Count < 50) errors.Add(message); }
    private static XmlReaderSettings SafeXml() => new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = TransformationEngine.MaxCharacters, MaxCharactersFromEntities = 0 };
    private static XmlSchemaSet Compile(string definition)
    {
        using var inspect = XmlReader.Create(new StringReader(definition), SafeXml());
        var document = XDocument.Load(inspect); XNamespace xs = "http://www.w3.org/2001/XMLSchema";
        if (document.Descendants().Any(x => x.Name == xs + "include" || x.Name == xs + "import" || x.Name == xs + "redefine")) throw new ArgumentException("External schema references are prohibited.");
        if (document.Descendants().Any(x => x.Name == xs + "pattern" || x.Name == xs + "assert" || x.Name == xs + "assertion")) throw new ArgumentException("Executable or regex XSD assertions are outside the bounded schema subset.");
        if (document.Descendants().Attributes().Where(x => x.Name.LocalName is "minOccurs" or "maxOccurs").Any(x => !int.TryParse(x.Value, out var count) || count is < 0 or > 1000)) throw new ArgumentException("XSD occurrence bounds must be numeric and at most 1000; unbounded is not supported.");
        if (document.Descendants().Any(x => x.Ancestors().Count() > 32) || document.Descendants().Count() > 1000) throw new ArgumentException("XSD structure limit exceeded.");
        var schemas = new XmlSchemaSet { XmlResolver = null };
        using var reader = XmlReader.Create(new StringReader(definition), SafeXml()); schemas.Add(null, reader); schemas.Compile(); return schemas;
    }
    private sealed record Column(string Name, string Type, bool Required);
    private static List<Column> Columns(string definition)
    {
        using var document = JsonDocument.Parse(definition, new() { MaxDepth = 8 }); var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 1 || root.EnumerateObject().Any(x => x.Name != "columns") || !root.TryGetProperty("columns", out var list) || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() is < 1 or > 100) throw new ArgumentException("CSV definition requires 1..100 columns.");
        var result = new List<Column>();
        foreach (var item in list.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object || item.EnumerateObject().Any(x => x.Name is not ("name" or "type" or "required")) || item.EnumerateObject().Select(x => x.Name).Distinct().Count() != item.EnumerateObject().Count()) throw new ArgumentException("Invalid CSV column definition.");
            var name = item.GetProperty("name").GetString() ?? ""; var type = item.GetProperty("type").GetString() ?? "";
            if (name.Length is < 1 or > 100 || name.Any(char.IsControl) || type is not ("string" or "number" or "boolean") || result.Any(x => x.Name == name)) throw new ArgumentException("CSV names must be bounded unique names and supported types.");
            result.Add(new(name, type, item.TryGetProperty("required", out var required) && required.GetBoolean()));
        }
        return result;
    }
    private static readonly HashSet<string> Keywords = ["type", "properties", "required", "items", "enum", "additionalProperties", "minLength", "maxLength", "minimum", "maximum"];
    private static void CheckJsonDefinition(JsonElement schema, int depth, ref int budget)
    {
        if (++budget > 1000 || depth > 16 || schema.ValueKind != JsonValueKind.Object) throw new ArgumentException("Schema must be bounded objects with maximum depth 16 and 1000 nodes.");
        var seen = new HashSet<string>();
        foreach (var property in schema.EnumerateObject())
        {
            if (!seen.Add(property.Name) || !Keywords.Contains(property.Name)) throw new ArgumentException("Unknown or duplicate JSON schema keyword.");
            switch (property.Name)
            {
                case "type": if (property.Value.ValueKind != JsonValueKind.String || property.Value.GetString() is not ("object" or "array" or "string" or "number" or "integer" or "boolean" or "null")) throw new ArgumentException("Unsupported JSON type."); break;
                case "properties":
                    if (property.Value.ValueKind != JsonValueKind.Object) throw new ArgumentException("properties must be an object.");
                    var names = new HashSet<string>();
                    foreach (var child in property.Value.EnumerateObject()) { if (child.Name.Length > 100 || !names.Add(child.Name)) throw new ArgumentException("Invalid/duplicate property name."); CheckJsonDefinition(child.Value, depth + 1, ref budget); } break;
                case "items": CheckJsonDefinition(property.Value, depth + 1, ref budget); break;
                case "required": if (property.Value.ValueKind != JsonValueKind.Array || property.Value.GetArrayLength() > 100 || property.Value.EnumerateArray().Any(x => x.ValueKind != JsonValueKind.String || x.GetString()!.Length > 100)) throw new ArgumentException("required must contain bounded property names."); break;
                case "enum": if (property.Value.ValueKind != JsonValueKind.Array || property.Value.GetArrayLength() is < 1 or > 100 || property.Value.EnumerateArray().Any(x => x.ValueKind is JsonValueKind.Array or JsonValueKind.Object)) throw new ArgumentException("enum requires bounded scalar values."); break;
                case "additionalProperties": if (property.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) throw new ArgumentException("additionalProperties must be boolean."); break;
                case "minLength": case "maxLength": if (!property.Value.TryGetInt32(out var length) || length is < 0 or > 1_000_000) throw new ArgumentException("Invalid string length limit."); break;
                case "minimum": case "maximum": if (!property.Value.TryGetDecimal(out _)) throw new ArgumentException("Numeric bound must be decimal."); break;
            }
        }
    }
    private static void CheckJson(JsonElement data, JsonElement schema, string path, List<string> errors, ref int budget)
    {
        if (++budget > 10000) throw new ArgumentException("Schema validation work limit exceeded.");
        if (schema.TryGetProperty("type", out var type))
        {
            var matches = type.GetString() switch { "object" => data.ValueKind == JsonValueKind.Object, "array" => data.ValueKind == JsonValueKind.Array, "string" => data.ValueKind == JsonValueKind.String, "number" => data.ValueKind == JsonValueKind.Number, "integer" => data.ValueKind == JsonValueKind.Number && data.TryGetDecimal(out var n) && n == decimal.Truncate(n), "boolean" => data.ValueKind is JsonValueKind.True or JsonValueKind.False, "null" => data.ValueKind == JsonValueKind.Null, _ => false };
            if (!matches) { Add(errors, path + ": wrong type."); return; }
        }
        if (schema.TryGetProperty("enum", out var values) && !values.EnumerateArray().Any(x => ScalarEqual(x, data))) Add(errors, path + ": outside enum.");
        if (data.ValueKind == JsonValueKind.Object)
        {
            if (schema.TryGetProperty("required", out var required)) foreach (var key in required.EnumerateArray()) if (!data.TryGetProperty(key.GetString()!, out _)) Add(errors, path + "." + key.GetString() + ": required.");
            var hasProperties = schema.TryGetProperty("properties", out var properties); var names = new HashSet<string>();
            foreach (var item in data.EnumerateObject())
            {
                if (!names.Add(item.Name)) Add(errors, path + ": duplicate property.");
                if (hasProperties && properties.TryGetProperty(item.Name, out var child)) CheckJson(item.Value, child, path + "." + item.Name, errors, ref budget);
                else if (schema.TryGetProperty("additionalProperties", out var extra) && !extra.GetBoolean()) Add(errors, path + "." + item.Name + ": additional property.");
            }
        }
        if (data.ValueKind == JsonValueKind.Array && schema.TryGetProperty("items", out var items)) { var i = 0; foreach (var item in data.EnumerateArray()) CheckJson(item, items, path + "[" + i++ + "]", errors, ref budget); }
        if (data.ValueKind == JsonValueKind.String)
        {
            var length = data.GetString()!.EnumerateRunes().Count();
            if (schema.TryGetProperty("minLength", out var min) && length < min.GetInt32() || schema.TryGetProperty("maxLength", out var max) && length > max.GetInt32()) Add(errors, path + ": string length.");
        }
        if (data.ValueKind == JsonValueKind.Number && (schema.TryGetProperty("minimum", out _) || schema.TryGetProperty("maximum", out _)))
        {
            if (!data.TryGetDecimal(out var number)) { Add(errors, path + ": decimal range exceeded."); return; }
            if (schema.TryGetProperty("minimum", out var min) && number < min.GetDecimal() || schema.TryGetProperty("maximum", out var max) && number > max.GetDecimal()) Add(errors, path + ": numeric bound.");
        }
    }
    private static bool ScalarEqual(JsonElement a, JsonElement b) => a.ValueKind == b.ValueKind && (a.ValueKind switch
    {
        JsonValueKind.String => a.GetString() == b.GetString(),
        JsonValueKind.Number => a.TryGetDecimal(out var x) && b.TryGetDecimal(out var y) ? x == y : a.GetRawText() == b.GetRawText(),
        JsonValueKind.True or JsonValueKind.False or JsonValueKind.Null => true,
        _ => false
    });
}
