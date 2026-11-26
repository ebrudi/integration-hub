# Implemented EDI profiles

Updated 2026-11-26: eight deliberately bounded synthetic structural profiles. Phase III adds INVOIC/DESADV/ORDRSP D96A and X12 810/856/997 004010 while preserving the original ORDERS/850 identifiers and declared validation behavior below. This is not full EDIFACT/X12 conformance, trading-partner certification or a licensed standards distribution. No private company mapping or licensed implementation guide is included.

## Phase III additional profiles

| Identifier | Synthetic body scope |
|---|---|
| INVOIC-D96A-synthetic-v1 | BGM380, DTM, optional NAD, LIN/QTY47/MOA203, UNS, MOA39; line and invoice totals match |
| DESADV-D96A-synthetic-v1 | BGM351, DTM, optional NAD, one CPS1, LIN/QTY12, UNS |
| ORDRSP-D96A-synthetic-v1 | BGM231/function29, DTM, optional NAD, LIN/QTY21, UNS |
| 810-004010-synthetic-v1 | BIG, IT1 lines, TDS integer cents, CTT; quantity/price totals match |
| 856-004010-synthetic-v1 | BSN, fixed shipment/order hierarchy and repeated item HL/LIN/SN1 groups, CTT |
| 997-004010-synthetic-v1 | One AK1/AK2/AK5/AK9 acknowledgment, accepted/rejected statuses and counts |

The six new profiles enforce their explicitly listed segment/element/component structure and qualifiers. They share the bounded interchange envelope codec with the original profiles. Complete grammars, API examples, fixtures and actual EDI/XML test evidence are in [Phase III EDI/XML delivery](../phase-iii/EDI_XML.md). Additional transaction families, versions, tax/allowance details, arbitrary shipment hierarchies and complete code lists remain unsupported.

## Shared representation and bounds

`EdiCodec.Parse(string)` returns `EdiDocument` with `standard`, `profile`, `separators` and `segments`. Every segment contains a `tag` and an ordered array `elements`; each element is an ordered array of component strings. Positions and empty elements/components are preserved. JSON and XML are structural projections, not order-to-ERP business maps. `ToJson` emits camelCase; `ToXml` emits `edi/segment/element/component`, with positions starting at one. These methods accept an already parsed document.

`Serialize(EdiDocument)` supports only that structural model. It validates the structure, escapes EDIFACT reserved characters, regenerates the text and reparses it through the same profile checks. It does not synthesize counts, generate control numbers, map arbitrary business JSON, execute code, or repair invalid documents. Output normalization removes formatting line breaks, emits UNA for EDIFACT, and preserves semantic values; byte-for-byte preservation is not promised.

Bounds: UTF-8 input at most 1,048,576 bytes, output at most 1,048,576 ASCII characters, 10,000 segments, 100 elements per segment, 32 components per element, 4,096 characters per component. Data is printable ASCII only, even under UNOC. One initial BOM and CR/LF between segments are accepted. Final terminator is mandatory. Separators must be distinct printable ASCII punctuation. Malformed syntax/profile/envelopes raise `FormatException`; resource limits raise `ArgumentException`. Explicit null structural members are rejected during serialization.

## ORDERS-D96A-synthetic-v1

One UNB interchange containing one UNH message; no groups or concatenated interchanges. Default separators are component `:`, element `+`, decimal `.`, release `?`, reserved space and terminator `'`. Optional nine-character UNA may replace the component/element/release/terminator characters; decimal dot and reserved space remain fixed. Release sequences preserve escaped separators, release characters and decimal dot. Unknown or incomplete release sequences are rejected. Repetition syntax is unsupported.

Accepted sequence:

```text
UNB UNH BGM DTM NAD* (LIN QTY)+ UNS UNT UNZ
```

UNB has exactly five elements: `UNOC:3`, nonempty sender, nonempty receiver, valid `yyMMdd:HHmm` timestamp and nonempty interchange reference. UNH has exactly two elements: nonempty reference and `ORDERS:D:96A:UN`. UNT has exactly two elements; its positive count includes UNH through UNT and its reference equals UNH01. UNZ has exactly two elements; count is one and its reference equals UNB05.

BGM01 is `220`. DTM is `137:yyyyMMdd:102` with a real calendar date. At least one LIN/QTY pair is required. QTY is `21:quantity` with a positive invariant decimal. UNS01 is `S`. NAD and LIN details are retained structurally; comprehensive qualifier/code-list, cardinality, length and business consistency checks are outside this profile. Additional elements within accepted business segments are bounded and preserved; their semantics are not validated. This is intentionally a narrower transport skeleton, not a claim that every accepted business field conforms to D96A.

## 850-004010-synthetic-v1

One ISA interchange, one GS group and one ST transaction. ISA is exactly 106 characters including terminator. Element separator is character 4, component separator character 105, terminator character 106 (one-based). Every fixed ISA field boundary and all sixteen element delimiters are checked. ISA16 is retained as declaration data, rather than split into an empty composite. There is no X12 release character; reserved delimiters in scalar output values are rejected.

Accepted sequence:

```text
ISA GS ST BEG PO1+ CTT SE GE IEA
```

ISA has sixteen elements, ISA11 `U`, ISA12 `00401`, nine-digit ISA13, ISA14 `0` or `1`, ISA15 `T` (test only), and matching ISA16. Sender/receiver must be nonblank and the ISA date/time must be valid. GS has eight elements, GS01 `PO`, GS07 `X`, GS08 `004010`, valid `yyyyMMdd`/`HHmm` and a nonempty control reference. ST is `850` plus nonempty reference. SE, GE and IEA each have two elements. SE counts ST through SE and repeats ST02; GE counts one transaction and repeats GS06; IEA counts one group and repeats ISA13.

BEG01 `00`, BEG02 `SA`, BEG05 valid `yyyyMMdd`; PO102 positive invariant decimal, PO104 nonnegative invariant decimal. CTT01 equals the number of PO1 lines. Other business elements/components are preserved within shared limits, without comprehensive code lists, required product identifiers, lengths, unit conversions or partner-specific semantics. Production ISA indicator `P` is deliberately rejected. ISA repetition handling from newer versions is unsupported.

## Public references and verification

The [UNECE ORDERS D96A message definition](https://service.unece.org/trade/untdid/d96a/trmd/orders_d.htm), [segment table](https://service.unece.org/trade/untdid/d96a/trmd/orders_s.htm) and [UNT definition](https://unece.org/fileadmin/DAM/trade/untdid/d96a/trsd/trsdunt.htm) establish the public message/envelope context. [X12 transaction descriptions](https://x12.org/products/transaction-sets) identify 850 as a purchase order. [Microsoft's EDI envelope implementation documentation](https://learn.microsoft.com/en-us/biztalk/core/edi-headers-and-trailers) explains fixed ISA widths and envelope nesting. These references inform a local synthetic implementation and do not grant standards licenses or certify it.

`EdiCodecTests` covers both fixtures, JSON/XML projection, structural round trips, release characters, custom delimiters, exact ISA widths, counts/references at every envelope level, unsupported messages/versions, invalid dates/quantities/prices, malformed/truncated input, delimiter injection and every resource limit. Actual results belong in the phase report; endpoint authorization and browser behavior are verified separately by root/frontend owners.
