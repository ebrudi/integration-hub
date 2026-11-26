using System.Globalization;

namespace IntegrationHub.Application.Edi;

public static partial class EdiCodec
{
    static string DetectProfile(string standard, IReadOnlyList<EdiSegment> a)
    {
        if (standard == "EDIFACT")
        {
            if (a.Count < 2 || a[1].Tag != "UNH") throw new FormatException("UNH message header required at segment 2.");
            return E(a[1], 2) + "-D96A-synthetic-v1";
        }
        if (a.Count < 3 || a[2].Tag != "ST") throw new FormatException("ST transaction header required at segment 3.");
        return E(a[2], 1) + "-004010-synthetic-v1";
    }

    static string X12Functional(string type) => type switch
    {
        "850" => "PO", "810" => "IN", "856" => "SH", "997" => "FA", _ => throw new FormatException("Unsupported X12 transaction type.")
    };

    static void Shape(EdiSegment s, params int[] componentCounts) => Require(s.Elements.Count == componentCounts.Length && s.Elements.Select(x => x.Count).SequenceEqual(componentCounts), $"{s.Tag}: unsupported element/component structure.");
    static bool Date(string value) => DateTime.TryParseExact(value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    static decimal Amount(EdiSegment s, int element, int component = 0, bool positive = false)
    {
        Require(decimal.TryParse(E(s, element, component), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) && (positive ? value > 0 : value >= 0), $"{s.Tag} element {element}, component {component + 1}: bounded unsigned decimal required.");
        return value;
    }
    static void Text(EdiSegment s, int element, int max = 100) => Require(E(s, element).Length is > 0 && E(s, element).Length <= max, $"{s.Tag} element {element}: nonempty text up to {max} characters required.");

    static void ValidateEdifactBody(IReadOnlyList<EdiSegment> envelope, string type)
    {
        if (type == "ORDERS") { ValidateLegacyOrders(envelope); return; }
        var a = envelope.Skip(2).Take(envelope.Count - 4).ToArray();
        Require(a.Length >= 5 && a[0].Tag == "BGM" && a[1].Tag == "DTM", $"{type}: BGM and DTM must lead the body.");
        Shape(a[0], 1, 1, 1); Text(a[0], 2);
        var bgm = type switch { "ORDERS" => "220", "INVOIC" => "380", "DESADV" => "351", "ORDRSP" => "231", _ => throw new FormatException("Unsupported EDIFACT message.") };
        Require(E(a[0], 1) == bgm && E(a[0], 3) == (type == "ORDRSP" ? "29" : "9"), $"{type}: BGM document/function qualifier mismatch.");
        Shape(a[1], 3);
        Require(E(a[1], 1) == "137" && E(a[1], 1, 2) == "102" && Date(E(a[1], 1, 1)), "DTM element 1: valid 137 date with format 102 required.");
        int index = 2;
        while (index < a.Length && a[index].Tag == "NAD")
        {
            var nad = a[index++]; Shape(nad, 1, 3);
            Require(E(nad, 1) is "BY" or "SU" or "DP", "NAD: only synthetic BY/SU/DP party roles supported.");
            Text(nad, 2); Require(E(nad, 2, 1) == "" && E(nad, 2, 2) == "92", "NAD: synthetic identification agency 92 required.");
        }
        if (type == "DESADV")
        {
            Require(index < a.Length && a[index].Tag == "CPS", "DESADV: one CPS packing hierarchy is required.");
            Shape(a[index], 1); Require(E(a[index++], 1) == "1", "CPS: only the single synthetic packing level 1 is supported.");
        }
        int lines = 0; decimal invoiceSum = 0;
        var quantityQualifier = type switch { "INVOIC" => "47", "DESADV" => "12", _ => "21" };
        while (index < a.Length && a[index].Tag == "LIN")
        {
            var line = a[index++]; Shape(line, 1, 1, 2);
            Require(Count(line, 1) == ++lines && E(line, 2) == "" && E(line, 3).Length > 0 && E(line, 3, 1) == "SA", "LIN: sequential line number and synthetic SA item identifier required.");
            Require(index < a.Length && a[index].Tag == "QTY", "LIN requires QTY.");
            var qty = a[index++]; Shape(qty, 2); Require(E(qty, 1) == quantityQualifier, $"QTY: {type} requires qualifier {quantityQualifier}."); _ = Amount(qty, 1, 1, true);
            if (type == "INVOIC")
            {
                Require(index < a.Length && a[index].Tag == "MOA", "INVOIC line requires MOA 203 amount.");
                var amount = a[index++]; Shape(amount, 2); Require(E(amount, 1) == "203", "INVOIC line MOA requires qualifier 203.");
                try { invoiceSum = checked(invoiceSum + Amount(amount, 1, 1)); } catch (OverflowException) { throw new FormatException("INVOIC total exceeds decimal limits."); }
            }
        }
        Require(lines > 0 && index < a.Length && a[index].Tag == "UNS", $"{type}: at least one line and summary UNS required.");
        Shape(a[index], 1); Require(E(a[index++], 1) == "S", "UNS requires summary qualifier S.");
        if (type == "INVOIC")
        {
            Require(index < a.Length && a[index].Tag == "MOA", "INVOIC summary requires MOA 39 total.");
            var total = a[index++]; Shape(total, 2); Require(E(total, 1) == "39" && Amount(total, 1, 1) == invoiceSum, "INVOIC MOA 39 must equal synthetic line amounts (no taxes/charges supported).");
        }
        Require(index == a.Length, $"{type}: unsupported segment order or trailing segment at body position {index + 1}.");
    }

    static void ValidateX12Body(IReadOnlyList<EdiSegment> envelope, string type)
    {
        var a = envelope.Skip(3).Take(envelope.Count - 6).ToArray();
        switch (type)
        {
            case "850": ValidateLegacy850(envelope); break;
            case "810": ValidateInvoice(a); break;
            case "856": ValidateShipment(a); break;
            case "997": ValidateAcknowledgment(a); break;
            default: throw new FormatException("Unsupported X12 transaction body.");
        }
    }

    // Preserve the original declared purchase-order profile semantics. Additional bounded
    // business fields were intentionally retained rather than exhaustively validated.
    static void ValidateLegacyOrders(IReadOnlyList<EdiSegment> a)
    {
        var tags = a.Skip(2).Take(a.Count - 4).Select(s => s.Tag).ToArray();
        Require(tags.Length >= 5 && tags[0] == "BGM" && tags[1] == "DTM" && tags[^1] == "UNS", "ORDERS requires BGM, DTM, line group and UNS.");
        int i = 2;
        while (i < tags.Length && tags[i] == "NAD") i++;
        int lines = 0;
        while (i < tags.Length - 1 && tags[i] == "LIN") { i++; Require(i < tags.Length - 1 && tags[i++] == "QTY", "LIN requires QTY."); lines++; }
        Require(lines > 0 && i == tags.Length - 1, "Unsupported ORDERS segment order.");
        Require(E(a[2], 1) == "220" && E(a[^3], 1) == "S", "Only purchase orders with summary section supported.");
        foreach (var dtm in a.Where(s => s.Tag == "DTM")) Require(E(dtm, 1) == "137" && E(dtm, 1, 2) == "102" && DateTime.TryParseExact(E(dtm, 1, 1), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _), "DTM requires valid 137 date in format 102.");
        foreach (var qty in a.Where(s => s.Tag == "QTY")) Require(E(qty, 1) == "21" && decimal.TryParse(E(qty, 1, 1), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) && n > 0, "QTY requires positive ordered quantity.");
    }

    static void ValidateLegacy850(IReadOnlyList<EdiSegment> a)
    {
        Require(a[3].Tag == "BEG" && a[^4].Tag == "CTT" && a.Skip(4).Take(a.Count - 8).All(s => s.Tag == "PO1"), "Only BEG, PO1 lines and CTT supported.");
        Require(Count(a[^4], 1) == a.Count - 8, "CTT line count mismatch.");
        Require(E(a[3], 1) == "00" && E(a[3], 2) == "SA" && DateTime.TryParseExact(E(a[3], 5), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _), "BEG requires original standalone order and valid date.");
        foreach (var line in a.Where(s => s.Tag == "PO1")) Require(decimal.TryParse(E(line, 2), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) && n > 0 && decimal.TryParse(E(line, 4), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price) && price >= 0, "PO1 requires positive quantity and nonnegative price.");
    }

    static void ValidateX12Line(EdiSegment line, string tag, int number)
    {
        Require(line.Tag == tag, $"Expected {tag} line at body position {number + 1}.");
        Shape(line, 1, 1, 1, 1, 1, 1, 1);
        Require(Count(line, 1) == number && E(line, 3) == "EA" && E(line, 5) == "" && E(line, 6) == "SK", $"{tag}: sequential item, EA unit and SK product qualifier required.");
        _ = Amount(line, 2, positive: true); _ = Amount(line, 4); Text(line, 7);
    }

    static void ValidateInvoice(EdiSegment[] a)
    {
        Require(a.Length >= 4 && a[0].Tag == "BIG" && a[^2].Tag == "TDS" && a[^1].Tag == "CTT", "810 requires BIG, IT1 lines, TDS and CTT.");
        Shape(a[0], 1, 1, 1, 1); Text(a[0], 2); Text(a[0], 4);
        Require(Date(E(a[0], 1)) && E(a[0], 3) == "", "BIG: valid invoice date and empty purchase date required.");
        decimal total = 0;
        for (int i = 1; i < a.Length - 2; i++)
        {
            ValidateX12Line(a[i], "IT1", i);
            try { total = checked(total + checked(Amount(a[i], 2, positive: true) * Amount(a[i], 4))); } catch (OverflowException) { throw new FormatException("810 total exceeds decimal limits."); }
        }
        Shape(a[^2], 1); var cents = E(a[^2], 1);
        Require(cents.Length > 0 && cents.All(char.IsAsciiDigit) && decimal.TryParse(cents, NumberStyles.None, CultureInfo.InvariantCulture, out var tds) && tds / 100m == total, "TDS cents must equal synthetic line amounts (no taxes/charges supported).");
        Shape(a[^1], 1); Require(Count(a[^1], 1) == a.Length - 3, "CTT invoice line count mismatch.");
    }

    static void ValidateShipment(EdiSegment[] a)
    {
        Require(a.Length >= 9 && a[0].Tag == "BSN" && a[1].Tag == "HL" && a[2].Tag == "TD1" && a[3].Tag == "HL" && a[4].Tag == "PRF" && a[^1].Tag == "CTT", "856: expected BSN, shipment/TD1, order/PRF, item groups and CTT.");
        Shape(a[0], 1, 1, 1, 1); Text(a[0], 2);
        Require(E(a[0], 1) == "00" && DateTime.TryParseExact(E(a[0], 3) + E(a[0], 4), "yyyyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _), "BSN: original shipment and valid date/time required.");
        Shape(a[1], 1, 1, 1); Require(E(a[1], 1) == "1" && E(a[1], 2) == "" && E(a[1], 3) == "S", "HL: shipment level 1 required.");
        Shape(a[2], 1, 1); Require(E(a[2], 1) == "CTN25", "TD1: synthetic CTN25 package required."); _ = Count(a[2], 2);
        Shape(a[3], 1, 1, 1); Require(E(a[3], 1) == "2" && E(a[3], 2) == "1" && E(a[3], 3) == "O", "HL: order level 2 must reference shipment 1.");
        Shape(a[4], 1); Text(a[4], 1);
        int index = 5, level = 3;
        while (index < a.Length - 1)
        {
            Require(index + 2 < a.Length - 1 && a[index].Tag == "HL" && a[index + 1].Tag == "LIN" && a[index + 2].Tag == "SN1", "856: each item requires HL/LIN/SN1.");
            var hl = a[index++]; Shape(hl, 1, 1, 1); Require(Count(hl, 1) == level++ && E(hl, 2) == "2" && E(hl, 3) == "I", "HL: sequential item must reference order 2.");
            var lin = a[index++]; Shape(lin, 1, 1, 1); Require(E(lin, 1) == "" && E(lin, 2) == "SK", "LIN: synthetic SK item qualifier required."); Text(lin, 3);
            var sn1 = a[index++]; Shape(sn1, 1, 1, 1); Require(E(sn1, 1) == "" && E(sn1, 3) == "EA", "SN1: empty line ID and EA unit required."); _ = Amount(sn1, 2, positive: true);
        }
        Shape(a[^1], 1); Require(Count(a[^1], 1) == level - 1, "CTT hierarchical level count mismatch.");
    }

    static void ValidateAcknowledgment(EdiSegment[] a)
    {
        Require(a.Select(x => x.Tag).SequenceEqual(new[] { "AK1", "AK2", "AK5", "AK9" }), "997: one AK1/AK2/AK5/AK9 acknowledgment required.");
        Shape(a[0], 1, 1); Shape(a[1], 1, 1); Shape(a[2], 1); Shape(a[3], 1, 1, 1, 1);
        Require(X12Functional(E(a[1], 1)) == E(a[0], 1) && E(a[1], 1) != "997", "AK1 functional code must match the acknowledged supported transaction.");
        Text(a[0], 2); Text(a[1], 2);
        Require(E(a[2], 1) is "A" or "R" && E(a[3], 1) == E(a[2], 1), "AK5/AK9: matching accepted A or rejected R status required.");
        Require(Count(a[3], 2) == 1 && Count(a[3], 3) == 1 && E(a[3], 4) == (E(a[2], 1) == "A" ? "1" : "0"), "AK9: one included/received transaction and matching acceptance count required.");
    }
}
