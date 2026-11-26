using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace IntegrationHub.Application.Edi;

public sealed record EdiSeparators(char Element, char Component, char Segment, char? Release);
public sealed record EdiSegment(string Tag, IReadOnlyList<IReadOnlyList<string>> Elements);
public sealed record EdiDocument(string Standard, string Profile, EdiSeparators Separators, IReadOnlyList<EdiSegment> Segments);

/// <summary>Bounded structural EDI codec with deliberately narrow synthetic transaction profiles.</summary>
public static partial class EdiCodec
{
    public static IReadOnlyList<string> SupportedProfiles { get; } = Array.AsReadOnly(EdiSamples.All.Select(x => x.Profile).ToArray());
    public const int MaxBytes = 1_048_576;
    public const int MaxSegments = 10_000;
    public const int MaxElements = 100;
    public const int MaxComponents = 32;
    public const int MaxValueLength = 4096;

    public static EdiDocument Parse(string payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (Encoding.UTF8.GetByteCount(payload) > MaxBytes) throw new ArgumentException("EDI input exceeds 1 MiB.");
        var text = (payload.StartsWith('\uFEFF') ? payload[1..] : payload).Trim();
        EdiSeparators separators;
        string standard, profile;
        if (text.StartsWith("UNA", StringComparison.Ordinal) || text.StartsWith("UNB", StringComparison.Ordinal))
        {
            standard = "EDIFACT"; profile = "ORDERS-D96A-synthetic-v1";
            separators = new('+', ':', '\'', '?');
            if (text.StartsWith("UNA", StringComparison.Ordinal))
            {
                if (text.Length < 9 || text[5] != '.' || text[7] != ' ') throw new FormatException("UNA requires decimal dot and reserved space for syntax version 3.");
                separators = new(text[4], text[3], text[8], text[6]);
                text = text[9..].TrimStart('\r', '\n');
            }
        }
        else if (text.StartsWith("ISA", StringComparison.Ordinal))
        {
            standard = "X12"; profile = "850-004010-synthetic-v1";
            if (text.Length < 106) throw new FormatException("X12 ISA must contain 106 characters including terminator.");
            separators = new(text[3], text[104], text[105], null);
            int[] boundaries = [3, 6, 17, 20, 31, 34, 50, 53, 69, 76, 81, 83, 89, 99, 101, 103];
            if (boundaries.Any(i => text[i] != separators.Element) || text[..105].Count(c => c == separators.Element) != 16)
                throw new FormatException("X12 ISA fixed element widths are invalid.");
        }
        else throw new FormatException("Expected EDIFACT UNB/UNA or X12 ISA.");
        ValidateSeparators(separators);
        var segments = Tokenize(text, separators);
        profile = DetectProfile(standard, segments);
        var document = new EdiDocument(standard, profile, separators, segments);
        Validate(document);
        return document;
    }

    static void ValidateSeparators(EdiSeparators s)
    {
        var chars = new List<char> { s.Element, s.Component, s.Segment };
        if (s.Release is { } release) chars.Add(release);
        if (chars.Distinct().Count() != chars.Count || chars.Any(c => c < 33 || c > 126 || char.IsLetterOrDigit(c)))
            throw new FormatException("EDI separators must be distinct printable ASCII punctuation.");
    }

    static IReadOnlyList<EdiSegment> Tokenize(string text, EdiSeparators s)
    {
        var result = new List<EdiSegment>();
        var elements = new List<IReadOnlyList<string>>();
        var components = new List<string>();
        var value = new StringBuilder();
        string? tag = null;
        bool escaped = false;
        void EndValue()
        {
            components.Add(value.ToString()); value.Clear();
            if (components.Count > MaxComponents) throw new ArgumentException("EDI component limit exceeded.");
        }
        void EndElement()
        {
            EndValue();
            if (tag is null)
            {
                if (components.Count != 1) throw new FormatException("Invalid segment tag.");
                tag = components[0];
            }
            else elements.Add(components.ToArray());
            components.Clear();
            if (elements.Count > MaxElements) throw new ArgumentException("EDI element limit exceeded.");
        }
        foreach (char c in text)
        {
            if (!escaped && value.Length == 0 && tag is null && components.Count == 0 && c is '\r' or '\n') continue;
            if (escaped)
            {
                if (c != s.Element && c != s.Component && c != s.Segment && c != s.Release && c != '.') throw new FormatException("Invalid EDIFACT release sequence.");
                value.Append(c); escaped = false;
            }
            else if (c == s.Release) escaped = true;
            // ISA16 declares the component separator; it is data in this single field.
            else if (c == s.Component && !(tag == "ISA" && elements.Count == 15)) EndValue();
            else if (c == s.Element) EndElement();
            else if (c == s.Segment)
            {
                EndElement();
                if (tag is null || tag.Length is < 2 or > 3 || !tag.All(ch => ch is >= 'A' and <= 'Z' or >= '0' and <= '9')) throw new FormatException("Invalid segment tag.");
                result.Add(new(tag, elements.ToArray()));
                if (result.Count > MaxSegments) throw new ArgumentException("EDI segment limit exceeded.");
                elements.Clear(); tag = null;
            }
            else
            {
                if (c < 32 || c > 126) throw new FormatException("Profiles permit printable ASCII data only.");
                value.Append(c);
            }
            if (value.Length > MaxValueLength) throw new ArgumentException("EDI value length exceeded.");
        }
        if (escaped || value.Length != 0 || tag is not null || components.Count != 0 || elements.Count != 0) throw new FormatException("EDI requires a final segment terminator and complete release sequence.");
        return result;
    }

    static string E(EdiSegment s, int index, int component = 0)
    {
        if (index < 1 || s.Elements.Count < index || s.Elements[index - 1].Count <= component) throw new FormatException($"Missing {s.Tag} element {index}.");
        return s.Elements[index - 1][component];
    }
    static void Require(bool valid, string message) { if (!valid) throw new FormatException(message); }
    static int Count(EdiSegment s, int index)
    {
        var v = E(s, index);
        if (s.Elements[index - 1].Count != 1 || v.Length == 0 || !v.All(char.IsAsciiDigit) || !int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n < 1) throw new FormatException($"Invalid {s.Tag} count.");
        return n;
    }
    static void Validate(EdiDocument d)
    {
        var a = d.Segments;
        Require(a.Count is >= 7 and <= MaxSegments, "Invalid segment count.");
        if (d.Standard == "EDIFACT")
        {
            Require(SupportedProfiles.Contains(d.Profile) && d.Profile.EndsWith("-D96A-synthetic-v1", StringComparison.Ordinal) && d.Separators.Release is not null, "Unsupported EDIFACT profile.");
            Require(a[0].Tag == "UNB" && a[1].Tag == "UNH" && a[^2].Tag == "UNT" && a[^1].Tag == "UNZ", "One UNB/UNH/UNT/UNZ envelope required.");
            Require(E(a[0], 1) == "UNOC" && E(a[0], 1, 1) == "3", "Only UNOC syntax version 3 supported.");
            Require(a[0].Elements.Count == 5 && a[1].Elements.Count == 2 && a[^2].Elements.Count == 2 && a[^1].Elements.Count == 2, "Unsupported EDIFACT envelope elements.");
            Require(a[0].Elements.Select(e => e.Count).SequenceEqual(new[] { 2, 1, 1, 2, 1 }) && a[1].Elements.Select(e => e.Count).SequenceEqual(new[] { 1, 4 }) && a[^2].Elements.All(e => e.Count == 1) && a[^1].Elements.All(e => e.Count == 1), "Unsupported EDIFACT envelope component structure.");
            Require(E(a[0], 2).Length > 0 && E(a[0], 3).Length > 0 && E(a[0], 5).Length > 0 && E(a[1], 1).Length > 0, "EDIFACT sender, receiver and references required.");
            Require(DateTime.TryParseExact(E(a[0], 4) + E(a[0], 4, 1), "yyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _), "Invalid UNB date/time.");
            Require(d.Profile == E(a[1], 2) + "-D96A-synthetic-v1" && E(a[1], 2, 1) == "D" && E(a[1], 2, 2) == "96A" && E(a[1], 2, 3) == "UN", "Only declared D96A UN synthetic profiles supported.");
            Require(Count(a[^2], 1) == a.Count - 2 && E(a[^2], 2) == E(a[1], 1), "UNT count/reference mismatch.");
            Require(Count(a[^1], 1) == 1 && E(a[^1], 2) == E(a[0], 5), "UNZ count/reference mismatch.");
            ValidateEdifactBody(a, E(a[1], 2));
        }
        else if (d.Standard == "X12")
        {
            Require(SupportedProfiles.Contains(d.Profile) && d.Profile.EndsWith("-004010-synthetic-v1", StringComparison.Ordinal) && d.Separators.Release is null, "Unsupported X12 profile.");
            Require(a.Count >= 9 && a[0].Tag == "ISA" && a[1].Tag == "GS" && a[2].Tag == "ST" && a[^3].Tag == "SE" && a[^2].Tag == "GE" && a[^1].Tag == "IEA", "One ISA/GS/ST/SE/GE/IEA envelope required.");
            Require(E(a[0], 12) == "00401" && E(a[1], 8) == "004010" && X12Functional(E(a[2], 1)) == E(a[1], 1) && d.Profile == E(a[2], 1) + "-004010-synthetic-v1", "Only declared 004010 synthetic profiles with matching functional groups supported.");
            Require(a[0].Elements.Count == 16 && a[1].Elements.Count == 8 && a[2].Elements.Count == 2 && a[^3].Elements.Count == 2 && a[^2].Elements.Count == 2 && a[^1].Elements.Count == 2, "Unsupported X12 envelope elements.");
            Require(new[] { a[0], a[1], a[2], a[^3], a[^2], a[^1] }.All(s => s.Elements.All(e => e.Count == 1)), "X12 envelope elements must be scalar.");
            Require(E(a[0], 11) == "U" && E(a[0], 13).Length == 9 && E(a[0], 13).All(char.IsAsciiDigit) && E(a[0], 14) is "0" or "1" && E(a[0], 15) == "T" && E(a[0], 16) == d.Separators.Component.ToString(), "ISA requires numeric control, acknowledgement flag and test indicator T.");
            Require(E(a[0], 6).Trim().Length > 0 && E(a[0], 8).Trim().Length > 0 && E(a[1], 6).Length > 0 && E(a[2], 2).Length > 0 && E(a[1], 7) == "X", "X12 identities and controls required.");
            Require(DateTime.TryParseExact(E(a[0], 9) + E(a[0], 10), "yyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) && DateTime.TryParseExact(E(a[1], 4) + E(a[1], 5), "yyyyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _), "Invalid X12 envelope date/time.");
            Require(Count(a[^3], 1) == a.Count - 4 && E(a[^3], 2) == E(a[2], 2), "SE count/reference mismatch.");
            Require(Count(a[^2], 1) == 1 && E(a[^2], 2) == E(a[1], 6), "GE count/reference mismatch.");
            Require(Count(a[^1], 1) == 1 && E(a[^1], 2) == E(a[0], 13), "IEA count/reference mismatch.");
            ValidateX12Body(a, E(a[2], 1));
        }
        else throw new FormatException("Unsupported EDI standard.");
        foreach (var segment in a)
            foreach (var element in segment.Elements)
                Require(element.Count > 0 && element.All(v => v is not null), "Null/empty structural elements are invalid.");
    }

    public static string Serialize(EdiDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Separators is null || document.Segments is null) throw new FormatException("Missing EDI structure.");
        ValidateSeparators(document.Separators);
        if (document.Segments.Count > MaxSegments) throw new ArgumentException("EDI segment limit exceeded.");
        var s = document.Separators;
        var output = new StringBuilder();
        if (document.Standard == "EDIFACT") output.Append("UNA").Append(s.Component).Append(s.Element).Append('.').Append(s.Release).Append(' ').Append(s.Segment);
        foreach (var segment in document.Segments)
        {
            if (segment is null || segment.Tag is null || segment.Elements is null || segment.Elements.Count > MaxElements || segment.Tag.Length is < 2 or > 3 || !segment.Tag.All(c => c is >= 'A' and <= 'Z' or >= '0' and <= '9')) throw new FormatException("Invalid EDI segment structure.");
            output.Append(segment.Tag);
            for (int i = 0; i < segment.Elements.Count; i++)
            {
                var element = segment.Elements[i];
                if (element is null || element.Count is < 1 or > MaxComponents) throw new FormatException("Invalid EDI component structure.");
                output.Append(s.Element);
                for (int j = 0; j < element.Count; j++)
                {
                    if (j > 0) output.Append(s.Component);
                    var value = element[j];
                    if (value is null || value.Length > MaxValueLength) throw new FormatException("Invalid EDI value length.");
                    foreach (var c in value)
                    {
                        if (output.Length >= MaxBytes - 2) throw new ArgumentException("EDI output exceeds 1 MiB.");
                        if (c < 32 || c > 126) throw new FormatException("Profiles permit printable ASCII only.");
                        bool isaDeclaration = document.Standard == "X12" && segment.Tag == "ISA" && i == 15 && value.Length == 1 && c == s.Component;
                        if (!isaDeclaration && (c == s.Element || c == s.Component || c == s.Segment || c == s.Release))
                        {
                            if (s.Release is not { } release) throw new FormatException("X12 data cannot contain separators.");
                            output.Append(release);
                        }
                        output.Append(c);
                    }
                }
            }
            output.Append(s.Segment);
            if (output.Length > MaxBytes) throw new ArgumentException("EDI output exceeds 1 MiB.");
        }
        Validate(document);
        var encoded = output.ToString();
        Parse(encoded); // Generated structures must satisfy exactly the same profile and envelope checks.
        return encoded;
    }

    public static string ToJson(EdiDocument document) => JsonSerializer.Serialize(document, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
    public static string ToXml(EdiDocument document) => new XElement("edi", new XAttribute("standard", document.Standard), new XAttribute("profile", document.Profile), document.Segments.Select(s => new XElement("segment", new XAttribute("tag", s.Tag), s.Elements.Select((e, i) => new XElement("element", new XAttribute("position", i + 1), e.Select((v, j) => new XElement("component", new XAttribute("position", j + 1), v))))))).ToString();
}
