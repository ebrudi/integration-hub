namespace IntegrationHub.Application.Edi;

public sealed record EdiExample(string Profile, string Payload);

/// <summary>Original synthetic structural fixtures; these are not licensed implementation guides.</summary>
public static class EdiSamples
{
    static string Edifact(string type, string body) => $"UNB+UNOC:3+SYNTHETICBUYER+SYNTHETICSUPPLIER+261126:0900+DEMO1'UNH+1+{type}:D:96A:UN'{body}UNT+{body.Count(c => c == '\'') + 2}+1'UNZ+1+DEMO1'";
    static string X12(string type, string functional, string body) => $"ISA*00*          *00*          *ZZ*SYNBUYER       *ZZ*SYNSUPPLIER    *261126*0900*U*00401*000000001*0*T*:~GS*{functional}*SYNBUYER*SYNSUPPLIER*20261126*0900*1*X*004010~ST*{type}*0001~{body}SE*{body.Count(c => c == '~') + 2}*0001~GE*1*1~IEA*1*000000001~";

    public static IReadOnlyList<EdiExample> All { get; } = Array.AsReadOnly(new[]
    {
        new EdiExample("ORDERS-D96A-synthetic-v1", Edifact("ORDERS", "BGM+220+DEMO-1001+9'DTM+137:20261126:102'NAD+BY+SYNBUYER::92'NAD+SU+SYNSUPPLIER::92'LIN+1++DEMO-TEAL-01:SA'QTY+21:2'UNS+S'")),
        new EdiExample("INVOIC-D96A-synthetic-v1", Edifact("INVOIC", "BGM+380+INV-DEMO-1001+9'DTM+137:20261126:102'NAD+BY+SYNBUYER::92'LIN+1++DEMO-TEAL-01:SA'QTY+47:2'MOA+203:251.00'UNS+S'MOA+39:251.00'")),
        new EdiExample("DESADV-D96A-synthetic-v1", Edifact("DESADV", "BGM+351+SHIP-DEMO-1001+9'DTM+137:20261126:102'CPS+1'LIN+1++DEMO-TEAL-01:SA'QTY+12:2'UNS+S'")),
        new EdiExample("ORDRSP-D96A-synthetic-v1", Edifact("ORDRSP", "BGM+231+ACK-DEMO-1001+29'DTM+137:20261126:102'LIN+1++DEMO-TEAL-01:SA'QTY+21:2'UNS+S'")),
        new EdiExample("850-004010-synthetic-v1", X12("850", "PO", "BEG*00*SA*DEMO-1001**20261126~PO1*1*2*EA*125.50**SK*DEMO-TEAL-01~CTT*1~")),
        new EdiExample("810-004010-synthetic-v1", X12("810", "IN", "BIG*20261126*INV-DEMO-1001**DEMO-1001~IT1*1*2*EA*125.50**SK*DEMO-TEAL-01~TDS*25100~CTT*1~")),
        new EdiExample("856-004010-synthetic-v1", X12("856", "SH", "BSN*00*SHIP-DEMO-1001*20261126*0900~HL*1**S~TD1*CTN25*1~HL*2*1*O~PRF*DEMO-1001~HL*3*2*I~LIN**SK*DEMO-TEAL-01~SN1**2*EA~CTT*3~")),
        new EdiExample("997-004010-synthetic-v1", X12("997", "FA", "AK1*PO*1~AK2*850*0001~AK5*A~AK9*A*1*1*1~"))
    });
}
