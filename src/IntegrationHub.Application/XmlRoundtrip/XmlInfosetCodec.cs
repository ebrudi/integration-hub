using System.Text;
using System.Xml;

namespace IntegrationHub.Application.XmlRoundtrip;

public sealed record XmlDeclarationInfo(string Version, string? Encoding = null, string? Standalone = null);
public sealed record XmlInfosetAttribute(string Prefix, string LocalName, string NamespaceUri, string Value);
public sealed record XmlInfosetNode(string Kind, string? Prefix = null, string? LocalName = null, string? NamespaceUri = null,
    string? Value = null, bool EmptyElement = false, IReadOnlyList<XmlInfosetAttribute>? Attributes = null, IReadOnlyList<XmlInfosetNode>? Children = null);
public sealed record XmlInfosetDocument(string Version, XmlDeclarationInfo? Declaration, IReadOnlyList<XmlInfosetNode> Nodes, bool ByteOrderMark = false, string? ByteEncoding = null);

/// <summary>An explicit ordered XML infoset, independent of the legacy mapping projection.</summary>
public static class XmlInfosetCodec
{
    public const int MaxBytes = 1_048_576;
    public const int MaxNodes = 10_000;
    public const int MaxDepth = 64;
    public const int MaxAttributes = 128;
    const string Xmlns = "http://www.w3.org/2000/xmlns/";
    public static IReadOnlyList<string> Limitations { get; } = Array.AsReadOnly(new[]
    {
        "Ordered element/text/CDATA/comment/PI content, namespace URI/prefix, attributes and empty-element style are preserved.",
        "UTF-8 and UTF-16 encodings only. String input records a declaration but has no original byte encoding/BOM; use parse-bytes for byte input.",
        "XML parser normalizes line endings and attribute whitespace. Quote style, character/entity reference spelling and declaration whitespace are not preserved.",
        "DTD, external entities, external schemas, XML 1.1 and arbitrary node types are rejected. This infoset is not the legacy mapping JSON projection."
    });

    public static XmlInfosetDocument Parse(string payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (Encoding.UTF8.GetByteCount(payload) > MaxBytes) throw new ArgumentException("XML input exceeds 1 MiB.");
        using var reader = XmlReader.Create(new StringReader(payload.StartsWith('\uFEFF') ? payload[1..] : payload), ReaderSettings());
        return Read(reader, false);
    }

    public static XmlInfosetDocument ParseBytes(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length > MaxBytes) throw new ArgumentException("XML input exceeds 1 MiB.");
        using var stream = new MemoryStream(bytes, false);
        using var reader = XmlReader.Create(stream, ReaderSettings());
        var bom = bytes.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }) || bytes.AsSpan().StartsWith(new byte[] { 0xFF, 0xFE }) || bytes.AsSpan().StartsWith(new byte[] { 0xFE, 0xFF });
        var span = bytes.AsSpan();
        if (span.StartsWith(new byte[] { 0, 0, 0xFE, 0xFF }) || span.StartsWith(new byte[] { 0xFF, 0xFE, 0, 0 }) || span.StartsWith(new byte[] { 0, 0, 0, 0x3C }) || span.StartsWith(new byte[] { 0x3C, 0, 0, 0 })) throw new FormatException("UTF-32 is outside this XML profile.");
        string actual = span.StartsWith(new byte[] { 0xFE, 0xFF }) || span.StartsWith(new byte[] { 0, 0x3C }) ? "UTF-16BE"
            : span.StartsWith(new byte[] { 0xFF, 0xFE }) || span.StartsWith(new byte[] { 0x3C, 0 }) ? "UTF-16LE" : "UTF-8";
        var document = Read(reader, bom) with { ByteEncoding = actual };
        _ = EffectiveEncoding(document);
        return document;
    }

    static XmlReaderSettings ReaderSettings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxBytes,
        MaxCharactersFromEntities = 0, IgnoreWhitespace = false, IgnoreComments = false, IgnoreProcessingInstructions = false,
        ConformanceLevel = ConformanceLevel.Document, CheckCharacters = true
    };

    static XmlInfosetDocument Read(XmlReader reader, bool bom)
    {
        var roots = new List<XmlInfosetNode>();
        var stack = new Stack<(XmlInfosetNode Node, List<XmlInfosetNode> Children)>();
        XmlDeclarationInfo? declaration = null;
        int count = 0;
        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.EndElement) { stack.Pop(); continue; }
            if (++count > MaxNodes) throw new ArgumentException("XML node limit exceeded.");
            if (reader.Depth > MaxDepth) throw new ArgumentException("XML depth limit exceeded.");
            XmlInfosetNode node;
            switch (reader.NodeType)
            {
                case XmlNodeType.XmlDeclaration:
                    declaration = new(reader.GetAttribute("version")!, reader.GetAttribute("encoding"), reader.GetAttribute("standalone"));
                    if (declaration.Version != "1.0" || declaration.Standalone is not (null or "yes" or "no")) throw new FormatException("Only XML 1.0 declarations are supported.");
                    _ = ResolveEncoding(declaration.Encoding, bom);
                    continue;
                case XmlNodeType.Element:
                    if (reader.AttributeCount > MaxAttributes) throw new ArgumentException("XML attribute limit exceeded.");
                    var prefix = reader.Prefix; var local = reader.LocalName; var ns = reader.NamespaceURI; var empty = reader.IsEmptyElement;
                    var attrs = new List<XmlInfosetAttribute>();
                    while (reader.MoveToNextAttribute()) attrs.Add(new(reader.Prefix, reader.LocalName, reader.NamespaceURI, reader.Value));
                    reader.MoveToElement();
                    var children = new List<XmlInfosetNode>();
                    node = new("element", prefix, local, ns, null, empty, attrs, children);
                    (stack.Count == 0 ? roots : stack.Peek().Children).Add(node);
                    if (!empty) stack.Push((node, children));
                    continue;
                case XmlNodeType.Text:
                case XmlNodeType.Whitespace:
                case XmlNodeType.SignificantWhitespace: node = new("text", Value: reader.Value); break;
                case XmlNodeType.CDATA: node = new("cdata", Value: reader.Value); break;
                case XmlNodeType.Comment: node = new("comment", Value: reader.Value); break;
                case XmlNodeType.ProcessingInstruction: node = new("pi", LocalName: reader.Name, Value: reader.Value); break;
                default: throw new FormatException("Unsupported XML node type.");
            }
            (stack.Count == 0 ? roots : stack.Peek().Children).Add(node);
        }
        if (stack.Count != 0 || roots.Count(x => x.Kind == "element") != 1) throw new FormatException("One complete XML root element required.");
        return new("xml-infoset-v1", declaration, roots, bom);
    }

    public static string Serialize(XmlInfosetDocument document)
    {
        ValidateDocument(document);
        var encoding = EffectiveEncoding(document);
        var buffer = new StringBuilder();
        if (document.Declaration is { } dec)
        {
            // The metadata is validated above. XmlWriter suppresses even an explicit xml PI when
            // OmitXmlDeclaration is true, so write this bounded declaration before the writer body.
            buffer.Append("<?xml version=\"1.0\"");
            if (dec.Encoding is not null) buffer.Append(" encoding=\"").Append(dec.Encoding).Append('"');
            if (dec.Standalone is not null) buffer.Append(" standalone=\"").Append(dec.Standalone).Append('"');
            buffer.Append("?>");
        }
        using (var text = new EncodedStringWriter(buffer, encoding))
        using (var writer = XmlWriter.Create(text, WriterSettings(encoding))) Write(writer, document);
        var xml = buffer.ToString();
        if (Encoding.UTF8.GetByteCount(xml) > MaxBytes * 2) throw new ArgumentException("XML output exceeds 2 MiB.");
        // Reparse enforces namespace bindings, reserved prefixes and complete document structure.
        using var check = XmlReader.Create(new StringReader(xml), ReaderSettings());
        _ = Read(check, document.ByteOrderMark);
        return xml;
    }

    public static byte[] SerializeBytes(XmlInfosetDocument document)
    {
        var xml = Serialize(document);
        var encoding = EffectiveEncoding(document);
        var bytes = encoding.GetBytes(xml);
        var preamble = encoding.GetPreamble();
        if (bytes.Length + preamble.Length > MaxBytes * 2) throw new ArgumentException("XML output exceeds 2 MiB.");
        return [..preamble, ..bytes];
    }

    static XmlWriterSettings WriterSettings(Encoding encoding) => new()
    {
        Encoding = encoding, OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize,
        CheckCharacters = true, ConformanceLevel = ConformanceLevel.Document
    };

    static void Write(XmlWriter writer, XmlInfosetDocument document)
    {
        foreach (var node in document.Nodes) WriteNode(writer, node);
        writer.Flush();
    }

    static void WriteNode(XmlWriter writer, XmlInfosetNode node)
    {
        switch (node.Kind)
        {
            case "element":
                writer.WriteStartElement(node.Prefix, node.LocalName!, node.NamespaceUri);
                foreach (var attribute in node.Attributes ?? [])
                {
                    if (attribute.NamespaceUri == Xmlns)
                    {
                        if (attribute.Prefix == "xmlns") writer.WriteAttributeString("xmlns", attribute.LocalName, Xmlns, attribute.Value);
                        else writer.WriteAttributeString("xmlns", attribute.Value);
                    }
                    else writer.WriteAttributeString(attribute.Prefix, attribute.LocalName, attribute.NamespaceUri, attribute.Value);
                }
                foreach (var child in node.Children ?? []) WriteNode(writer, child);
                if (node.EmptyElement) writer.WriteEndElement(); else writer.WriteFullEndElement();
                break;
            case "text": writer.WriteString(node.Value); break;
            case "cdata": writer.WriteCData(node.Value); break;
            case "comment": writer.WriteComment(node.Value); break;
            case "pi": writer.WriteProcessingInstruction(node.LocalName!, node.Value); break;
            default: throw new FormatException("Unsupported XML infoset node kind.");
        }
    }

    static void ValidateDocument(XmlInfosetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Version != "xml-infoset-v1" || document.Nodes is null) throw new FormatException("Unsupported or missing XML infoset document.");
        if (document.Declaration is { } d && (d.Version != "1.0" || d.Standalone is not (null or "yes" or "no"))) throw new FormatException("Only XML 1.0 declarations are supported.");
        _ = EffectiveEncoding(document);
        int nodes = 0; long characters = 0;
        void Text(string? s) { characters += s?.Length ?? 0; if (characters > MaxBytes) throw new ArgumentException("XML model text limit exceeded."); }
        void Visit(XmlInfosetNode node, int depth, bool top, Dictionary<string, string> inherited)
        {
            if (node is null || ++nodes > MaxNodes || depth > MaxDepth) throw new ArgumentException("XML node/depth limit exceeded.");
            Text(node.Prefix); Text(node.LocalName); Text(node.NamespaceUri); Text(node.Value);
            if (node.Kind == "element")
            {
                if (node.LocalName is null || node.Prefix is null || node.NamespaceUri is null || node.Value is not null) throw new FormatException("Element name, prefix and namespace required; value belongs in ordered text children.");
                XmlConvert.VerifyNCName(node.LocalName);
                if (node.Prefix.Length > 0) XmlConvert.VerifyNCName(node.Prefix);
                if (node.Attributes?.Count > MaxAttributes || node.EmptyElement && node.Children?.Count > 0) throw new FormatException("Invalid element attribute count or empty-element children.");
                var names = new HashSet<(string, string)>();
                var bindings = new Dictionary<string, string>(inherited, StringComparer.Ordinal);
                foreach (var a in node.Attributes ?? [])
                {
                    if (a is null || a.Prefix is null || a.LocalName is null || a.NamespaceUri is null || a.Value is null) throw new FormatException("Invalid XML attribute.");
                    Text(a.Prefix); Text(a.LocalName); Text(a.NamespaceUri); Text(a.Value);
                    XmlConvert.VerifyNCName(a.LocalName);
                    if (a.Prefix.Length > 0) XmlConvert.VerifyNCName(a.Prefix);
                    if (!names.Add((a.NamespaceUri, a.LocalName))) throw new FormatException("Duplicate expanded XML attribute name.");
                    if ((a.Prefix == "xmlns" || a.Prefix.Length == 0 && a.LocalName == "xmlns") != (a.NamespaceUri == Xmlns)) throw new FormatException("Invalid namespace declaration attribute.");
                    if (a.NamespaceUri.Length > 0 && a.NamespaceUri != Xmlns && a.Prefix.Length == 0) throw new FormatException("Namespaced attributes require an explicit prefix.");
                    if (a.NamespaceUri == Xmlns) bindings[a.Prefix == "xmlns" ? a.LocalName : ""] = a.Value;
                }
                if (!bindings.TryGetValue(node.Prefix, out var bound) || bound != node.NamespaceUri) throw new FormatException("Element prefix/default namespace does not match explicit namespace bindings.");
                foreach (var a in node.Attributes ?? [])
                    if (a.NamespaceUri != Xmlns && a.Prefix.Length > 0 && (!bindings.TryGetValue(a.Prefix, out var attributeNs) || attributeNs != a.NamespaceUri)) throw new FormatException("Attribute prefix does not match explicit namespace bindings.");
                foreach (var child in node.Children ?? []) Visit(child, depth + 1, false, bindings);
            }
            else
            {
                if (node.Kind is not ("text" or "cdata" or "comment" or "pi") || node.Prefix is not null || node.NamespaceUri is not null || node.Value is null || node.EmptyElement || node.Attributes is { Count: > 0 } || node.Children is { Count: > 0 }) throw new FormatException("Invalid XML leaf node.");
                if (node.Kind == "pi") { if (node.LocalName is null || node.LocalName.Equals("xml", StringComparison.OrdinalIgnoreCase)) throw new FormatException("Invalid processing instruction target."); XmlConvert.VerifyNCName(node.LocalName); }
                else if (node.LocalName is not null) throw new FormatException("Only processing instructions have a leaf target name.");
                if (top && node.Kind is not ("comment" or "pi") && (node.Kind != "text" || !string.IsNullOrWhiteSpace(node.Value))) throw new FormatException("Non-whitespace text and CDATA cannot occur outside the root.");
            }
        }
        var initial = new Dictionary<string, string>(StringComparer.Ordinal) { [""] = "", ["xml"] = "http://www.w3.org/XML/1998/namespace" };
        foreach (var node in document.Nodes) Visit(node, 0, true, initial);
        if (document.Nodes.Count(x => x.Kind == "element") != 1) throw new FormatException("One root element required.");
    }

    static Encoding ResolveEncoding(string? name, bool bom) => name?.ToUpperInvariant() switch
    {
        null or "UTF-8" or "UTF8" => new UTF8Encoding(bom, true),
        "UTF-16" or "UTF-16LE" => new UnicodeEncoding(false, bom, true),
        "UTF-16BE" => new UnicodeEncoding(true, bom, true),
        _ => throw new FormatException("Only UTF-8, UTF-16, UTF-16LE and UTF-16BE encodings are supported.")
    };

    static Encoding EffectiveEncoding(XmlInfosetDocument document)
    {
        var declared = document.Declaration?.Encoding?.ToUpperInvariant();
        var actual = document.ByteEncoding?.ToUpperInvariant();
        _ = ResolveEncoding(declared, document.ByteOrderMark);
        if (actual is not null)
        {
            if (actual is not ("UTF-8" or "UTF-16LE" or "UTF-16BE")) throw new FormatException("Unsupported XML byte encoding metadata.");
            if (declared is "UTF-8" or "UTF8" && actual != "UTF-8" || declared == "UTF-16LE" && actual != "UTF-16LE" || declared == "UTF-16BE" && actual != "UTF-16BE" || declared == "UTF-16" && actual == "UTF-8") throw new FormatException("XML declaration and byte encoding disagree.");
        }
        return ResolveEncoding(actual ?? declared, document.ByteOrderMark);
    }

    sealed class EncodedStringWriter(StringBuilder builder, Encoding encoding) : StringWriter(builder, System.Globalization.CultureInfo.InvariantCulture)
    {
        public override Encoding Encoding => encoding;
    }
}
