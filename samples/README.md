# Synthetic demo fixtures

Every name, identifier, business record and address in this directory is synthetic. Email addresses use the reserved `.invalid` domain. Never replace fixtures with customer payloads.

| Fixture | Intended exercise | Expected check |
|---|---|---|
| xml/order.xml | XML -> JSON -> local ERP | Preserve customer text, repeated lines, quantities and decimal amounts; XML namespace handling must be documented. |
| csv/customers.csv | CSV -> JSON | Three data rows; quoted comma, escaped quotes, embedded newline and negative decimal. |
| json/products.json | JSON -> XML | Two products; nested arrays, empty array, null, Unicode and escaped special characters. |
| xml/malformed-order.xml | Error and retry | Controlled parse failure and durable error history. Retrying unchanged malformed content must still fail safely; repair via a new corrected message unless an audited edit feature exists. |
| edi/orders-d96a.edi | EDIFACT ORDERS D96A fixture | Envelope/control reference and UNT count; this fixture does not imply implemented standards compliance. |
| edi/purchase-order-850-004010.edi | ANSI X12 850 004010 fixture | ISA fixed field widths, segment counts, matching control numbers. No production certification implied. |

No external endpoint is needed. Use only the local ERP mock. EDI fixtures are a roadmap/test input until parser support and automated validation are verified. A generic segment splitter is not full EDI semantic validation.

The file encoding is UTF-8. Expected typed values depend on the documented transformation convention: untyped XML/CSV text should not silently become numbers or booleans unless a mapping rule explicitly requests conversion.
