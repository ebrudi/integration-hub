# Phase III EDI and XML delivery

Implemented 2026-11-26 by the actual `phase3_edi_xml` agent. Existing transformation/mapping XML projection is unchanged; a separate explicit XML infoset provides the new roundtrip contract. No dependency, database, global tool, licensed standard document or other project was changed.

## Declared EDI profiles

All eight profiles are **synthetic structural subsets**, not complete implementations, certified standards or partner guides. EDIFACT uses the D96A message identifier with UNOC syntax 3; X12 uses 004010 transaction identifiers, ISA 00401 and test indicator T. One interchange/group/transaction only; printable ASCII; declared separators only. Existing ORDERS and 850 profile identifiers and all original tests remain intact.

| Profile | Supported body and key validation |
|---|---|
| ORDERS-D96A-synthetic-v1 | Original BGM220, DTM137/102, optional NAD, repeated LIN/positive QTY21, UNS S; bounded extra business fields retain Phase II compatibility |
| INVOIC-D96A-synthetic-v1 | BGM380/function9, DTM, optional NAD, repeated LIN/QTY47/MOA203, UNS S and MOA39 total equal to line amounts; no taxes/charges |
| DESADV-D96A-synthetic-v1 | BGM351/function9, DTM, optional NAD, one CPS1 packing level, LIN/QTY12 groups and UNS S |
| ORDRSP-D96A-synthetic-v1 | BGM231/function29, DTM, optional NAD, LIN/QTY21 and UNS S |
| 850-004010-synthetic-v1 | Original GS PO, BEG00/SA/date, PO1 positive quantity/nonnegative price and matching CTT; bounded extra business fields retain Phase II compatibility |
| 810-004010-synthetic-v1 | GS IN, BIG date/invoice/order reference, sequential IT1 lines, TDS integer cents equal quantity-times-price sum and CTT; no taxes/charges |
| 856-004010-synthetic-v1 | GS SH, BSN00 date/time, shipment HL1/TD1 CTN25, order HL2/PRF, sequential item HL/LIN/SN1 groups referencing order2, CTT hierarchy count |
| 997-004010-synthetic-v1 | GS FA, exactly AK1/AK2/AK5/AK9 for one supported transaction, matching A accepted or R rejected status/counts |

Common validation checks exact envelope element/component structure, identities, dates, control references, trailer counts, profile/function match and bounded body structure. Limits remain 1 MiB input/output, 10,000 segments, 100 elements/segment, 32 components/element, 4,096 characters/value. Error messages identify segment/element constraints; this is not comprehensive standard-level location or code-list validation.

Six new original synthetic fixture files are in `samples/edi/`: invoic/desadv/ordrsp D96A and 810/856/997 004010. `EdiSamples.All` also provides canonical samples for all eight profiles; the original four baseline fixtures remain unchanged.

## API and mapping

- `GET /api/edi/profiles`: eight declared identifiers.
- `GET /api/edi/examples`: `{profile,payload}` examples, authenticated read.
- Existing `POST /api/edi/parse {payload,outputFormat}` and `/serialize {document}` keep their contracts; structural JSON and XML project segment/element/component trees.
- `POST /api/edi/map {payload,rules,targetFormat}` parses/validates then runs the existing bounded mapping engine over structural JSON. Target is JSON or XML. Requires Operate authorization and the existing API rate limiter.

An ORDERS mapping can copy `segments.2.elements.1.0` into `orderId` and convert `segments.7.elements.0.1` to a number. Indices describe this explicit synthetic sample, not a general semantic EDI query language. Mapping expansion/source limits remain authoritative. Visual segment editing changes structural values, then uses the same serializer/profile validation; changing a transaction identifier alone does not make another valid profile.

Official public UNECE D96A reference URLs were attempted during review but returned HTTP403 in this environment. They were not downloaded or used as conformance evidence. No licensed X12 implementation guide was copied. The implemented grammar and synthetic tests are the authoritative claimed scope.

## Ordered XML infoset

`XmlInfosetCodec` stores an ordered tree with element prefix/localName/namespaceUri, ordered attributes, text/CDATA/comment/processing-instruction children and an empty-element flag. Document metadata records XML1.0 declaration fields, optional byte encoding and BOM. Prefix aliases for the same URI remain distinct; default namespace resets and `xml:*` attributes are supported. Repeating elements and mixed text/element order are preserved.

- `POST /api/xml/parse {payload}` returns `{document,xml,byteLength,encoding,limitations}`.
- `POST /api/xml/parse-bytes {base64}` decodes bounded bytes and also preserves actual UTF-8/UTF-16LE/UTF-16BE and BOM metadata.
- `POST /api/xml/serialize {document}` returns `{xml,base64,encoding}`; base64 represents the declared/recorded encoded bytes.

All require Operate authorization/rate limiting. Root must wire `MapXmlRoundtripEndpoints()` and configure an HTTP JSON depth sufficient for the explicit 64-level XML model. The original global request-byte cap still applies, including JSON/base64 overhead.

Limits: 1 MiB byte input, 10,000 nodes, 64 XML levels, 128 attributes/element, bounded model text and output. DTDs, external entities/resolvers, arbitrary node kinds and encodings other than UTF-8/UTF-16 are rejected. Edited models must have explicit consistent namespace bindings and one root. Namespace URI strings are data and never fetched.

### Fidelity boundary

This preserves a supported **parsed infoset**, not arbitrary source byte spelling. XML parsing normalizes literal line endings and attribute whitespace. Quote style, entity/reference spelling, declaration whitespace and `<x/>` spacing may change. Character-reference newline values are preserved by entitizing output where necessary. UTF-8/UTF-16 byte input retains endian/BOM/declaration metadata; string input has no original encoding bytes/BOM to recover. DTDs, XML1.1, schema-driven typing, signing/canonicalization and arbitrary encodings are outside scope. This model is intentionally separate from the legacy local-name business mapping JSON representation.

## Executed verification

Command:

```text
dotnet test tests/IntegrationHub.UnitTests --configuration Release --no-restore --filter "FullyQualifiedName~EdiCodecTests|FullyQualifiedName~EdiPhase3Tests|FullyQualifiedName~XmlRoundtripTests" --logger trx
```

Focused checkpoint: **102 passed, zero failed/skipped**, 302ms test duration; no compile warnings. One additional legacy extra-business-field compatibility regression was subsequently added and passed in root's final combined suite. Exact aggregate evidence belongs to TEST_REPORT; focused runs are not added again. Local ignored checkpoint evidence: `artifacts/phase3-edi-xml-unit.log` and `artifacts/phase3-edi-xml/edi-xml-phase3.trx`.

This includes all original EDI tests plus eight-profile structural JSON/XML/EDI roundtrips, count/segment corruption per profile, new profile-specific negative cases, accepted/rejected997 counts and actual mapping. XML tests cover namespace aliases/default resets, attributes, repeated elements, mixed content/CDATA/comment/PI, empty/full elements, Unicode, UTF-8/UTF-16 endian/BOM/declarations, malformed/XXE input, model injection, size/depth/node/attribute limits and normalized lexical fidelity.

Initial tests found nine XML declaration preservation failures because XmlWriter suppressed the explicit declaration when configured to omit its automatic declaration. A validated metadata prefix fixed the codec; tests were retained. A separate legacy workflow validation-code regression from parallel work was reported to root and fixed by its owner. No test or safety check was disabled. Final application wiring, Docker/browser/API evidence and combined totals belong to root TEST_REPORT.
