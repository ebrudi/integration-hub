# ADR 004 — Bounded deterministic mapping rules

Status: accepted, 2026-11-26.

Mappings are versioned declarative data. No JavaScript/C#/expression interpreter is available. The twelve supported operations are copy, constant, uppercase, lowercase, concat, default, number, date, add, multiply, boolean and conditional. Source paths read original input, targets create nested objects; duplicate and ancestor/descendant target collisions are rejected rather than overwritten.

ValidateRules checks configuration without executing source-dependent operations. Saving a date/arithmetic mapping must not require sample payloads. Runtime required-field, conversion and output checks remain separate. Definitions and previews are restricted by server role policies.

Decimals use invariant fixed-point syntax with sign/dot/whitespace, rejecting grouping and exponent forms. Arithmetic uses checked decimal and controlled validation errors. Dates accept only complete explicit calendar input formats, assume UTC when offset is omitted, and use a four-format output allowlist. Time-only/yearless inputs cannot introduce clock-dependent replay behavior.

Conditional values contain exactly equals/then/else string properties in depth-bounded JSON. Comparison is ordinal and branch output is literal text. Unknown/duplicate properties, nested expressions and arbitrary code are rejected. All operations retain per-field, rule-count, path-depth, input and cumulative output budgets.

This vocabulary deliberately omits loops, wildcard array expansion and chained expressions. Additions require deterministic parsing, bounds and regression evidence before UI exposure. See product/MAPPING_RULES.md for the exact public contract and TEST_REPORT.md for executed verification.
