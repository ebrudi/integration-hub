using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml;
using System.Xml.Linq;

namespace IntegrationHub.Application;
public record MappingRule(string? Source, string Target, string Operation = "copy", string? Value = null, bool Required = false);
public sealed partial class TransformationEngine
{
    public const int MaxCharacters = 1_000_000;
    public JsonNode Parse(string payload, string format)
    {
        if (payload == null || string.IsNullOrWhiteSpace(format))
            throw new ArgumentException("Payload and format are required.");
        if (payload.Length > MaxCharacters)
            throw new ArgumentException("Payload exceeds 1 MB character limit.");
        // A decoded UTF-8 file may retain its BOM. Count it toward the input limit
        // and remove exactly one marker at the start, leaving all content intact.
        if (payload.Length > 0 && payload[0] == '\uFEFF')
            payload = payload[1..];
        return format.ToUpperInvariant() switch
        {
            "JSON" => JsonNode.Parse(payload, new JsonNodeOptions(), new JsonDocumentOptions { MaxDepth = 64 }) ?? JsonValue.Create((string? )null)!,
            "XML" => ParseXml(payload),
            "CSV" => ParseCsv(payload),
            _ => throw new ArgumentException("Supported formats: XML, JSON, CSV.")};
    }

    public string Transform(string payload, string source, string target, IReadOnlyList<MappingRule>? rules = null)
    {
        var node = Parse(payload, source);
        if (rules is { Count: > 0 })
            node = Map(node, rules);
        var serialized = Serialize(node, target);
        if (serialized.Length > MaxCharacters * 2)
            throw new ArgumentException("Output exceeds 2 MB limit.");
        return serialized;
    }

    public string Serialize(JsonNode? node, string format) => format.ToUpperInvariant() switch
    {
        "JSON" => node?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) ?? "null",
        "XML" => new XDocument(ToXml("Root", node)).ToString(),
        "CSV" => ToCsv(node),
        _ => throw new ArgumentException("Supported formats: XML, JSON, CSV.")};
    static JsonNode ParseXml(string payload)
    {
        using var reader = XmlReader.Create(new StringReader(payload), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxCharacters, MaxCharactersFromEntities = 0 });
        var root = XDocument.Load(reader).Root ?? throw new ArgumentException("Missing XML root.");
        return new JsonObject
        {
            [root.Name.LocalName] = FromXml(root, 0)
        };
    }

    static JsonNode? FromXml(XElement element, int depth)
    {
        if ((string? )element.Attribute(XNamespace.Get("http://www.w3.org/2001/XMLSchema-instance") + "nil") == "true")
            return null;
        if (element.Attributes().Where(a => !a.IsNamespaceDeclaration).GroupBy(a => a.Name.LocalName).Any(g => g.Count() > 1))
            throw new ArgumentException("Ambiguous XML attribute names.");
        if (depth > 64)
            throw new ArgumentException("XML nesting exceeds 64.");
        if (!element.HasElements && !element.HasAttributes)
            return JsonValue.Create(element.Value);
        var result = new JsonObject();
        foreach (var a in element.Attributes().Where(a => !a.IsNamespaceDeclaration))
            result["@" + a.Name.LocalName] = a.Value;
        if (!element.HasElements)
        {
            result["#text"] = element.Value;
            return result;
        }

        foreach (var group in element.Elements().GroupBy(x => x.Name.LocalName))
        {
            if (group.Select(x => x.Name.NamespaceName).Distinct().Count() > 1)
                throw new ArgumentException("Ambiguous XML namespace local names.");
            result[group.Key] = group.Count() == 1 ? FromXml(group.First(), depth + 1) : new JsonArray(group.Select(x => FromXml(x, depth + 1)).ToArray());
        }

        return result;
    }

    static XElement ToXml(string name, JsonNode? node)
    {
        XmlConvert.VerifyName(name);
        var e = new XElement(name);
        if (node is JsonObject obj)
        {
            foreach (var p in obj)
            {
                if (p.Key.StartsWith('@'))
                    e.SetAttributeValue(p.Key[1..], Scalar(p.Value));
                else if (p.Key == "#text")
                    e.Add(new XText(Scalar(p.Value)));
                else if (p.Value is JsonArray arr)
                    foreach (var x in arr)
                        e.Add(ToXml(p.Key, x));
                else
                    e.Add(ToXml(p.Key, p.Value));
            }
        }
        else if (node is JsonArray arr)
        {
            foreach (var x in arr)
                e.Add(ToXml("Item", x));
        }
        else if (node is null)
            e.SetAttributeValue(XNamespace.Get("http://www.w3.org/2001/XMLSchema-instance") + "nil", "true");
        else
            e.Value = Scalar(node);
        return e;
    }

    static string Scalar(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : node?.ToJsonString() ?? "";
    public (IReadOnlyList<string> Headers, JsonArray Rows) ParseCsvWithHeaders(string input)
    {
        if (input is null || input.Length > MaxCharacters) throw new ArgumentException("CSV payload maximum 1 MB.");
        if (input.StartsWith('\uFEFF')) input = input[1..];
        var rows = ParseCsv(input, out var headers); return (headers, rows);
    }
    static JsonArray ParseCsv(string input) => ParseCsv(input, out _);
    static JsonArray ParseCsv(string input, out List<string> headers)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false, closed = false;
        for (int i = 0; i < input.Length; i++)
        {
            if (cell.Length > 100_000 || row.Count >= 256 || rows.Count > 10_000) throw new ArgumentException("CSV limits: 10000 data rows, 256 columns and 100000 characters per cell.");
            var c = input[i];
            if (quoted)
            {
                if (c == '"')
                {
                    if (i + 1 < input.Length && input[i + 1] == '"')
                    {
                        cell.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = false;
                        closed = true;
                    }
                }
                else
                    cell.Append(c);
                continue;
            }

            if (c == '"')
            {
                if (cell.Length > 0 || closed)
                    throw new ArgumentException("Invalid CSV quote.");
                quoted = true;
            }
            else if (c == ',')
            {
                row.Add(cell.ToString());
                cell.Clear();
                closed = false;
            }
            else if (c == '\r' || c == '\n')
            {
                if (c == '\r' && i + 1 < input.Length && input[i + 1] == '\n')
                    i++;
                row.Add(cell.ToString());
                rows.Add(row);
                row = [];
                cell.Clear();
                closed = false;
            }
            else
            {
                if (closed)
                    throw new ArgumentException("Unexpected data after CSV quote.");
                cell.Append(c);
            }
        }

        if (quoted)
            throw new ArgumentException("Unclosed CSV quote.");
        if (cell.Length > 0 || row.Count > 0 || closed)
        {
            row.Add(cell.ToString());
            rows.Add(row);
        }

        if (rows.Count == 0)
            throw new ArgumentException("CSV header required.");
        if (rows.Count > 10_001 || rows.Any(x => x.Count > 256 || x.Any(cell => cell.Length > 100_000))) throw new ArgumentException("CSV structure exceeds row/column/cell limits.");
        headers = rows[0];
        if (headers.Any(string.IsNullOrWhiteSpace) || headers.Distinct().Count() != headers.Count)
            throw new ArgumentException("CSV headers must be unique and nonempty.");
        var result = new JsonArray();
        foreach (var r in rows.Skip(1))
        {
            if (r.Count != headers.Count)
                throw new ArgumentException("CSV column count mismatch.");
            var o = new JsonObject();
            for (int i = 0; i < headers.Count; i++)
                o[headers[i]] = r[i];
            result.Add(o);
        }

        return result;
    }

    static string ToCsv(JsonNode? node)
    {
        var rows = node as JsonArray ?? throw new ArgumentException("CSV output requires an array of flat objects.");
        if (rows.Count > 10_000) throw new ArgumentException("CSV output maximum 10000 rows.");
        if (rows.Count == 0)
            return "";
        var headers = rows.OfType<JsonObject>().SelectMany(x => x.Select(p => p.Key)).Distinct().ToArray();
        if (headers.Length > 256) throw new ArgumentException("CSV output maximum 256 columns.");
        string Escape(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        var lines = new List<string>
        {
            string.Join(',', headers.Select(Escape))
        };
        foreach (var row in rows)
        {
            if (row is not JsonObject obj || obj.Any(p => p.Value is JsonObject or JsonArray))
                throw new ArgumentException("CSV output requires flat objects.");
            lines.Add(string.Join(',', headers.Select(h => Escape(Scalar(obj[h])))));
        }

        return string.Join("\r\n", lines);
    }

    public JsonObject Map(JsonNode? source, IReadOnlyList<MappingRule> rules)
    {
        ValidateRules(rules);
        return MapCore(source, rules, 0, new MappingBudget());
    }

    private JsonObject MapCore(JsonNode? source, IReadOnlyList<MappingRule> rules, int arrayDepth, MappingBudget collections)
    {
        if (rules.Count > 200)
            throw new ArgumentException("Maximum 200 mapping rules.");
        var output = new JsonObject();
        var budget = 0;
        foreach (var r in rules)
        {
            collections.Step();
            if (r == null)
                throw new ArgumentException("Rule cannot be null.");
            if (string.IsNullOrWhiteSpace(r.Target) || r.Target.Length > 200)
                throw new ArgumentException("Target path required, maximum 200 characters.");
            var value = Read(source, r.Source);
            if (value is JsonObject or JsonArray && (r.Operation?.ToLowerInvariant()is "date" or "add" or "multiply" or "boolean" or "conditional" or "lookup"))
                throw new ArgumentException("This mapping operation requires a scalar source.");
            var text = r.Operation?.ToLowerInvariant() == "array" ? "" : Scalar(value);
            if (text.Length > 100_000 || (r.Value?.Length ?? 0) > 100_000 || (r.Source?.Length ?? 0) > 200)
                throw new ArgumentException("Mapping field exceeds limit.");
            JsonNode? mapped = (r.Operation ?? "copy").ToLowerInvariant() switch
            {
                "copy" => value?.DeepClone(),
                "constant" => JsonValue.Create(r.Value),
                "uppercase" => JsonValue.Create(text.ToUpperInvariant()),
                "lowercase" => JsonValue.Create(text.ToLowerInvariant()),
                "default" => string.IsNullOrEmpty(text) ? JsonValue.Create(r.Value) : value?.DeepClone(),
                "concat" => JsonValue.Create(Concat(source, r.Source, r.Value)),
                "number" => JsonValue.Create(ParseNumber(text)),
                "date" => JsonValue.Create(FormatDate(text, r.Value)),
                "add" => JsonValue.Create(Calculate(text, r.Value, false)),
                "multiply" => JsonValue.Create(Calculate(text, r.Value, true)),
                "boolean" => JsonValue.Create(ParseBoolean(text)),
                "conditional" => JsonValue.Create(SelectCondition(text, r.Value)),
                "lookup" => JsonValue.Create(Lookup(text, r.Value)),
                "array" => MapArray(value, r.Value, arrayDepth, collections),
                _ => throw new ArgumentException("Unsupported mapping operation.")};
            var mappedLength = mapped?.ToJsonString().Length ?? 0;
            budget += mappedLength;
            collections.AddOutput(mappedLength);
            if (budget > MaxCharacters * 2)
                throw new ArgumentException("Mapping output exceeds 2 MB limit.");
            if (r.Required && (mapped == null || Scalar(mapped) == ""))
                throw new ArgumentException($"Required target: {r.Target}");
            var parts = r.Target.Split('.');
            if (parts.Length > 16 || parts.Any(p => string.IsNullOrWhiteSpace(p)))
                throw new ArgumentException("Invalid target path.");
            JsonObject current = output;
            foreach (var part in parts[..^1])
            {
                if (current[part] == null)
                    current[part] = new JsonObject();
                current = current[part] as JsonObject ?? throw new ArgumentException("Conflicting mapping paths.");
            }

            current[parts[^1]] = mapped;
        }

        return output;
    }

    static decimal ParseNumber(string text)
    {
        if (!decimal.TryParse(text, NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite | NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
            throw new ArgumentException("Numeric mapping value must be a valid decimal within the supported range.");
        return value;
    }

    static string Concat(JsonNode? node, string? paths, string? separator)
    {
        var result = new StringBuilder();
        foreach (var path in (paths ?? "").Split(','))
        {
            var value = Scalar(Read(node, path.Trim()));
            if (result.Length + value.Length + (separator?.Length ?? 1) > 100_000)
                throw new ArgumentException("Concatenation exceeds field limit.");
            if (result.Length > 0)
                result.Append(separator ?? " ");
            result.Append(value);
        }

        return result.ToString();
    }

    static JsonNode? Read(JsonNode? node, string? path)
    {
        if (string.IsNullOrEmpty(path))
            return null;
        foreach (var part in path.Split('.'))
        {
            if (node is JsonObject o)
                node = o[part];
            else if (node is JsonArray a && int.TryParse(part, out var index) && index >= 0 && index < a.Count)
                node = a[index];
            else
                return null;
        }

        return node;
    }
}
