# Mapping rule reference

Phase III preserves this business mapping projection. Namespace/prefix/mixed-content roundtrip uses a separate ordered [XML infoset](../phase-iii/EDI_XML.md), not the legacy local-name XML mapping representation. EDI structural data can be mapped through `/api/edi/map` using numeric dot-index paths such as `segments.2.elements.1.0`; this is explicit profile/sample mapping, not a generic semantic EDI query language.

Mapping definitions use a bounded declarative rule list. They never execute user-supplied C#, JavaScript or arbitrary expressions. The backend is authoritative; disabled UI controls are not authorization. Admin and Integration Developer may preview/save definitions; operational roles may execute messages with saved mappings.

This reference follows the implementation in `IntegrationHub.Application/TransformationEngine.cs`. The implemented rule contracts below were verified through backend tests, API smoke checks and real-browser mapping preview workflows. Exact commands, counts and checkpoint evidence are recorded in [TEST_REPORT](../TEST_REPORT.md). This reference describes the supported scope and does not certify production readiness.

## Definition shape

```json
{
  "name": "Commerce to ERP",
  "rules": [
    {"source": "order.id", "target": "orderNumber", "operation": "copy", "value": null, "required": true},
    {"source": "order.total", "target": "amount", "operation": "number", "required": true},
    {"source": "", "target": "currency", "operation": "constant", "value": "TRY"}
  ]
}
```

`source` is a dot-separated input path. Numeric components read array indexes, for example `lines.0.sku`. `target` is a dot-separated object path; missing parent objects are created. The `array` operation creates a target array by applying relative item rules. Arbitrary target index assignment, wildcard paths and escaped literal dots in field names remain unsupported. Conflicting parent/scalar paths fail validation. Duplicate exact target paths and ancestor/descendant target collisions are rejected during configuration validation.

`required` rejects a null/missing or empty-string result. Whitespace strings, zero and false are valid values; it is not a complete schema validator. Rules read the original input, not results produced by earlier rules.

## Original operations

| Operation | Source/value convention | Result |
|---|---|---|
| copy | source path | Deep copy preserving JSON scalar/object/array type. Missing path becomes null. |
| constant | value text | String constant. Null value produces null. |
| uppercase / lowercase | source path | Invariant-case string. Missing/null input becomes empty string. |
| default | source path, value fallback | Original value unless its text is missing/empty, then fallback string. |
| concat | comma-separated source paths; value separator | String concatenation, bounded during construction. No expression evaluation. |
| number | source path | Decimal parsed with invariant culture; invalid/out-of-range input is a controlled error. |

XML/CSV parsed scalar values are text; use explicit conversion rules for typed JSON output. Numeric input accepts a leading sign, surrounding whitespace and a dot decimal separator using invariant culture. Grouping commas, locale comma decimals, currency symbols and exponent notation are rejected. Binary floating-point arithmetic is not used for decimal mapping.

## Preview, save and execute

POST `/api/mappings/preview` accepts `{payload, sourceFormat, rules}`; payload is the serialized source text. It returns `{output}` containing serialized JSON text. POST `/api/mappings` saves `{name,rules}` and creates the next immutable version for that name. GET `/api/mappings` lists versions. A message submission's `mappingId` pins an exact saved version.

Saving calls dedicated configuration validation without executing data-dependent conversions. This checks operation/date format/operand/conditional configuration, path conflicts and limits without requiring source sample values. Preview against representative payloads remains necessary to validate required values and conversion behavior.

## Resource and security limits

- Input:1,000,000 characters; JSON parser depth64; XML DTD prohibited and resolver disabled.
- Rules: at most200; target/source path lengths at most200 characters; target nesting at most16.
- Source field/value and concatenation result:100,000 characters.
- Cumulative mapped serialized values and final serialized output:2,000,000 characters. Character counts are not byte limits; HTTP request cap is separate.
- Array mapping: at most200 source items per array, at most four nested array operations and2000 total rule/item work units per execution. Definition validation has a separate2000-rule budget. Nested serialized values count toward the shared2,000,000-character expansion budget at every produced level.
- Unsupported operations fail; numeric conversion overflow is a controlled validation error.
- No network calls, filesystem access, code loading or template execution are performed by mapping rules.

Object output is not a lossless schema round trip for arbitrary XML. Namespace URI/prefix normalization, mixed content and empty-array limitations are documented in README. Review [security findings](../security/REVIEW.md) and test report for observed limits rather than treating this reference as a production security guarantee.

## Advanced operations

These operations use the same `source`, `target`, `operation`, `value`, `required` rule shape. Each requires a scalar source; objects/arrays are rejected. Operation names are normalized to lowercase. No arbitrary code is evaluated.

| Operation | Value configuration | Output and validation |
|---|---|---|
| date | Exactly one of `yyyy-MM-dd`, `yyyyMMdd`, `O`, `dd.MM.yyyy` | String using invariant formatting. Explicit input timezone offset is preserved; absent offset is interpreted as UTC. |
| add | Invariant decimal operand, for example `10.25` | Decimal JSON number: source + operand. Invalid input/operand and decimal overflow fail. |
| multiply | Invariant decimal operand, for example `1.20` | Decimal JSON number: source × operand. No arbitrary arithmetic expressions. |
| boolean | Unused; omit or leave empty | Typed JSON boolean; accepts only exact lowercase `true` or `false`. Native JSON booleans are supported. `TRUE`, `1`, `yes`, missing/null and surrounding whitespace fail. |
| conditional | Serialized JSON object with exactly `equals`, `then`, `else`, all string values | Ordinal case-sensitive equality of source scalar text to `equals`; chosen branch is always a string. |

Date input uses strict invariant `TryParseExact` with complete calendar formats only: `yyyy-MM-dd`, `yyyyMMdd`, `dd.MM.yyyy`, and ISO `yyyy-MM-ddTHH:mmK`, `yyyy-MM-ddTHH:mm:ssK`, `yyyy-MM-ddTHH:mm:ss.FFFFFFFK`. Here `K` is the timezone part: explicit offset, `Z`, or omitted. Examples: `2026-11-26`, `20261126`, `26.11.2026`, `2026-11-26T10:15:00+03:00`, `2026-11-26T07:15:00Z`, `2026-11-26T10:15:00.1234567+03:00`. Omitted offset is UTC; explicit offset is retained rather than converted. Fractional seconds support up to seven digits. Time-only/yearless input is rejected, so parsing does not infer the replay date/year. Output formats are independently limited to the four values in the table above.

Conditional configuration is limited to100,000 characters and JSON depth4. Unknown, duplicate or missing keys, non-string branch values, arrays and nested configuration objects are rejected. Missing/null source is compared as empty text, so `equals:""` can explicitly match it. There are no regexes, comparison operators, scripts, templates, field lookups in branches or recursive rule evaluation. A branch such as `${code()}` is returned literally.

### Example

Input:

```json
{"order":{"date":"2026-11-26T10:15:00+03:00","amount":"25.50","active":"true","status":"approved"}}
```

Rules (these are the `rules` array inside a preview/save request):

```json
[
  {"source":"order.date","target":"businessDate","operation":"date","value":"yyyyMMdd","required":true},
  {"source":"order.amount","target":"amountWithFee","operation":"add","value":"10.25"},
  {"source":"order.amount","target":"doubleAmount","operation":"multiply","value":"2"},
  {"source":"order.active","target":"isActive","operation":"boolean"},
  {"source":"order.status","target":"routingState","operation":"conditional","value":"{\"equals\":\"approved\",\"then\":\"READY\",\"else\":\"HOLD\"}"}
]
```

Expected semantic JSON output:

```json
{"businessDate":"20261126","amountWithFee":35.75,"doubleAmount":51.00,"isActive":true,"routingState":"READY"}
```

Decimal lexical trailing zeros may differ after consumers parse/reserialize JSON; compare numeric meaning. To use a boolean or number as a conditional result, a later explicit typed branch feature would be needed: the current conditional operation returns strings only. Rules always read original input, so a subsequent rule cannot consume a target value produced by another rule.

## Collection and lookup operations

The engine supports fourteen operations: the twelve above plus `array` and `lookup`. Both use the existing rule shape and immutable mapping versions. Configuration is declarative JSON text in `value`; no expressions, network calls or code are evaluated.

`array` requires `source` to resolve to a JSON array of at most200 items. Missing/null/nonarray source is an error; an empty source array produces `[]`. Its `value` is a serialized JSON array of at most200 ordinary mapping rules. Each item is mapped to an object; all child source paths are relative to that item. A null/scalar item has no named source properties, so optional copies become null and defaults/constants still work; required child results fail normally. A child `array` can repeat nested arrays, up to four array levels. Definition validation recursively checks child operations, targets, conflicts and configuration without requiring or executing any sample payload. Unknown/duplicate child-rule properties, wrong field types and unsupported operations are rejected, including on import/save.

Example rule:

```json
{"source":"lines","target":"order.items","operation":"array","value":"[{\"source\":\"sku\",\"target\":\"code\",\"operation\":\"uppercase\"},{\"source\":\"qty\",\"target\":\"quantity\",\"operation\":\"number\"}]"}
```

For `{"lines":[{"sku":"one","qty":"2"},{"sku":"two","qty":"3"}]}`, the result is `{"order":{"items":[{"code":"ONE","quantity":2},{"code":"TWO","quantity":3}]}}`. The top-level source array is not stringified for the scalar100,000-character field limit; each child's scalar source/configuration remains bounded. The source input limit and global output/work limits still apply.

`lookup` requires exactly `{"values":{"A":"Active"},"default":"Unknown"}` in its `value` text. `values` is an object with at most200 unique ordinal case-sensitive keys and string values; `default` is a required string. Unknown/duplicate fields or entries, nonstring values, nested objects and malformed JSON are rejected. Configuration is at most100,000 characters. Scalar input text is matched exactly: `A` differs from `a`; missing/null source becomes empty text and matches an explicit empty key if present, otherwise the default. Object/array lookup sources are rejected. Results are strings; text resembling code is returned literally. A lookup can be used inside an array's item rules.

Example:

```json
{"source":"status","target":"state","operation":"lookup","value":"{\"values\":{\"A\":\"Active\",\"H\":\"Hold\"},\"default\":\"Unknown\"}"}
```

Array iteration preserves the existing XML local-name projection. It does not add namespace-URI/prefix round-trip fidelity, XSD validation, arbitrary tree editing or unrestricted wildcards.
