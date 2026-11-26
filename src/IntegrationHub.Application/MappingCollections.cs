using System.Text.Json;
using System.Text.Json.Nodes;

namespace IntegrationHub.Application;

public sealed partial class TransformationEngine
{
    private sealed class MappingBudget
    {
        private int work;
        private int output;
        public void Step() { if (++work > 2000) throw new ArgumentException("Mapping work budget exceeds 2000 rule applications."); }
        public void AddOutput(int length) { output += length; if (output > MaxCharacters * 2) throw new ArgumentException("Mapping output exceeds 2 MB limit."); }
    }

    private static IReadOnlyList<MappingRule> ParseItemRules(string? configuration)
    {
        if (configuration is null || configuration.Length > 100_000) throw new ArgumentException("Array rule configuration required, maximum 100000 characters.");
        try
        {
            using var document = JsonDocument.Parse(configuration, new JsonDocumentOptions { MaxDepth = 8 });
            if (document.RootElement.ValueKind != JsonValueKind.Array || document.RootElement.GetArrayLength() > 200) throw new ArgumentException("Array configuration must contain at most 200 item rules.");
            var rules = new List<MappingRule>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) throw new ArgumentException("Array item rule must be an object.");
                string? source = null, target = null, operation = "copy", value = null; bool required = false;
                var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var property in item.EnumerateObject())
                {
                    var name = property.Name.ToLowerInvariant();
                    if (name is not ("source" or "target" or "operation" or "value" or "required") || !keys.Add(name)) throw new ArgumentException("Unknown or duplicate array item rule field.");
                    if (name == "required")
                    {
                        if (property.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) throw new ArgumentException("Array item required field must be boolean.");
                        required = property.Value.GetBoolean(); continue;
                    }
                    if (property.Value.ValueKind is not (JsonValueKind.String or JsonValueKind.Null)) throw new ArgumentException("Array item rule fields must be strings or null.");
                    var text = property.Value.ValueKind == JsonValueKind.Null ? null : property.Value.GetString();
                    switch (name) { case "source": source = text; break; case "target": target = text; break; case "operation": operation = text; break; case "value": value = text; break; }
                }
                rules.Add(new(source, target!, operation!, value, required));
            }
            return rules;
        }
        catch (JsonException) { throw new ArgumentException("Invalid array item rules JSON configuration."); }
    }

    private JsonArray MapArray(JsonNode? value, string? configuration, int depth, MappingBudget budget)
    {
        if (depth >= 4) throw new ArgumentException("Array mapping nesting maximum 4.");
        if (value is not JsonArray array || array.Count > 200) throw new ArgumentException("Array mapping requires a source array of at most 200 items.");
        var rules = ParseItemRules(configuration);
        var output = new JsonArray();
        foreach (var item in array)
        {
            budget.Step(); // Empty item definitions still consume bounded work.
            output.Add(MapCore(item, rules, depth + 1, budget));
        }
        return output;
    }

    private static (Dictionary<string, string> Values, string Default) ParseLookup(string? configuration)
    {
        if (configuration is null || configuration.Length > 100_000) throw new ArgumentException("Lookup configuration required, maximum 100000 characters.");
        try
        {
            using var document = JsonDocument.Parse(configuration, new JsonDocumentOptions { MaxDepth = 4 });
            if (document.RootElement.ValueKind != JsonValueKind.Object) throw new ArgumentException("Lookup configuration must be an object.");
            var fields = new HashSet<string>(StringComparer.Ordinal);
            var values = new Dictionary<string, string>(StringComparer.Ordinal); string? fallback = null;
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Name is not ("values" or "default") || !fields.Add(property.Name)) throw new ArgumentException("Lookup requires exactly values and default fields.");
                if (property.Name == "default")
                {
                    if (property.Value.ValueKind != JsonValueKind.String) throw new ArgumentException("Lookup default must be a string.");
                    fallback = property.Value.GetString(); continue;
                }
                if (property.Value.ValueKind != JsonValueKind.Object) throw new ArgumentException("Lookup values must be a string dictionary.");
                foreach (var entry in property.Value.EnumerateObject())
                {
                    if (entry.Value.ValueKind != JsonValueKind.String || !values.TryAdd(entry.Name, entry.Value.GetString()!)) throw new ArgumentException("Lookup entries must be unique string values.");
                    if (values.Count > 200) throw new ArgumentException("Lookup maximum 200 entries.");
                }
            }
            if (fields.Count != 2 || fallback is null) throw new ArgumentException("Lookup requires values and default.");
            return (values, fallback);
        }
        catch (JsonException) { throw new ArgumentException("Invalid lookup JSON configuration."); }
    }

    private static string Lookup(string source, string? configuration)
    {
        var lookup = ParseLookup(configuration);
        return lookup.Values.GetValueOrDefault(source, lookup.Default);
    }
}
