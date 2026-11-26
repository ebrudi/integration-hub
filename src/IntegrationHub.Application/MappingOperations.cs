using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace IntegrationHub.Application;
public sealed partial class TransformationEngine
{
    private static readonly HashSet<string> Operations = ["copy", "constant", "uppercase", "lowercase", "default", "concat", "number", "date", "add", "multiply", "boolean", "conditional", "array", "lookup"];
    private static readonly HashSet<string> DateFormats = ["yyyy-MM-dd", "yyyyMMdd", "O", "dd.MM.yyyy"];
    public void ValidateRules(IReadOnlyList<MappingRule> rules)
        => ValidateRules(rules, 0, new MappingBudget());

    private void ValidateRules(IReadOnlyList<MappingRule> rules, int arrayDepth, MappingBudget budget)
    {
        if (rules == null || rules.Count > 200)
            throw new ArgumentException("Rules required, maximum 200 rules.");
        var paths = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rule in rules)
        {
            budget.Step();
            if (rule == null)
                throw new ArgumentException("Rule cannot be null.");
            if (string.IsNullOrWhiteSpace(rule.Target) || rule.Target.Length > 200 || rule.Target.Split('.').Length > 16 || rule.Target.Split('.').Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("Invalid target path.");
            if ((rule.Source?.Length ?? 0) > 200 || (rule.Value?.Length ?? 0) > 100_000)
                throw new ArgumentException("Mapping field exceeds limit.");
            foreach (var existing in paths)
                if (existing == rule.Target || existing.StartsWith(rule.Target + ".", StringComparison.Ordinal) || rule.Target.StartsWith(existing + ".", StringComparison.Ordinal))
                    throw new ArgumentException("Conflicting mapping paths.");
            paths.Add(rule.Target);
            var operation = (rule.Operation ?? "copy").ToLowerInvariant();
            if (!Operations.Contains(operation))
                throw new ArgumentException("Unsupported mapping operation.");
            if (operation == "date" && (rule.Value == null || !DateFormats.Contains(rule.Value)))
                throw new ArgumentException("Unsupported date output format.");
            if (operation is "add" or "multiply")
                ParseNumber(rule.Value ?? "");
            if (operation == "conditional")
                ParseCondition(rule.Value);
            if (operation == "lookup") ParseLookup(rule.Value);
            if (operation == "array")
            {
                if (arrayDepth >= 4) throw new ArgumentException("Array mapping nesting maximum 4.");
                ValidateRules(ParseItemRules(rule.Value), arrayDepth + 1, budget);
            }
        }
    }

    static string FormatDate(string text, string? format)
    {
        if (format == null || !DateFormats.Contains(format))
            throw new ArgumentException("Unsupported date output format.");
        if (!DateTimeOffset.TryParseExact(text, ["yyyy-MM-dd", "yyyyMMdd", "dd.MM.yyyy", "yyyy-MM-dd'T'HH:mmK", "yyyy-MM-dd'T'HH:mm:ssK", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
            throw new ArgumentException("Invalid date mapping value.");
        return date.ToString(format, CultureInfo.InvariantCulture);
    }

    static decimal Calculate(string text, string? operand, bool multiply)
    {
        var left = ParseNumber(text);
        var right = ParseNumber(operand ?? "");
        try
        {
            return multiply ? checked(left * right) : checked(left + right);
        }
        catch (OverflowException)
        {
            throw new ArgumentException("Arithmetic mapping exceeds decimal range.");
        }
    }

    static bool ParseBoolean(string text) => text switch
    {
        "true" => true,
        "false" => false,
        _ => throw new ArgumentException("Boolean mapping requires true or false.")};
    static (string Match, string Then, string Else) ParseCondition(string? configuration)
    {
        if (configuration == null || configuration.Length > 100_000)
            throw new ArgumentException("Conditional configuration required, maximum 100000 characters.");
        try
        {
            using var document = JsonDocument.Parse(configuration, new JsonDocumentOptions { MaxDepth = 4 });
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw new ArgumentException("Conditional configuration must be an object.");
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Name is not ("equals" or "then" or "else") || property.Value.ValueKind != JsonValueKind.String || !fields.TryAdd(property.Name, property.Value.GetString()!))
                    throw new ArgumentException("Conditional configuration requires exactly equals, then and else string fields.");
            }

            if (fields.Count != 3)
                throw new ArgumentException("Conditional configuration requires exactly equals, then and else string fields.");
            return (fields["equals"], fields["then"], fields["else"]);
        }
        catch (JsonException)
        {
            throw new ArgumentException("Invalid conditional JSON configuration.");
        }
    }

    static string SelectCondition(string text, string? configuration)
    {
        var condition = ParseCondition(configuration);
        return string.Equals(text, condition.Match, StringComparison.Ordinal) ? condition.Then : condition.Else;
    }
}
