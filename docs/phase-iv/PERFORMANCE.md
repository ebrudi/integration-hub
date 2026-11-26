# Phase IV bounded performance evidence

Measured 2026-11-26 on Windows10.0.26300,12 logical CPUs,15.8 GiB hostRAM; Docker reports12 CPUs/8,240,504,832 bytes VM RAM. SDK10.0.402/runtime10.0.13, Docker29.9.3/Compose5.7.1. Synthetic small local workloads only; no production SLO/capacity/HA claim.

## Engine

Command: dotnet run --project tests/IntegrationHub.Benchmarks --configuration Release --no-restore --verbosity quiet. Three transformation warmups then bounded sequential loops; no external I/O.

| Scenario | Bytes | Iterations | Total ms | Observed ops/s |
|---|---:|---:|---:|---:|
| XML to JSON |99|300|8.1918|36621.99|
| CSV100 rows to JSON |3184|100|25.0876|3986.03|
| JSON100 rows to XML |8973|100|80.8755|1236.47|
| Namespace infoset roundtrip |99|200|8.5303|23445.83|
| Large JSON to XML |250012|10|36.7974|271.76|

No-network three-node workflow100runs: median0.3496 ms, empirical p95 0.4616 ms. End-of-run working set52,588,544 bytes; not peak memory. Cumulative managed allocations differ from retained memory. Tiny JIT/cache-sensitive loops must not be extrapolated.

## API, queue and SQL

Command: node scripts/phase3-performance.mjs after fresh test stack stopped and main restart passed. Twenty alternating actual dashboard/message-list requests: median11.3142 ms, nearest-rank empirical p95 **18.9361 ms**. Eight real async XML→JSON→RabbitMQ→ERP jobs, concurrency4, allSuccessful in3663.3464 ms (observed2.18jobs/s with one-second observation granularity). SQL EXPLAIN ANALYZE metadata latest20 query: planning1.224 ms, execution0.238 ms, topplanLimit. Small warm local dataset only.

Baseline Phase IV run measured p95 47.3917 ms and eight jobs1127.5689 ms under different background activity. The earlier Phase III p95 24.34 ms is historical, not a fixed reproducible threshold. Percentile confidence intervals and sustained representative load are NOT TESTED.

Raw ignored evidence: artifacts/phase4-final-engine-performance-current.json, phase4-final-api-performance.json and phase4-baseline-performance.json. Container snapshots in the API JSON are observations, not reserved/peak memory.

Two simultaneous test stacks plus bind-mounted compilation exposed slow health subprocess imports. The old ERP urllib import alone took5.013 seconds against a3 second probe deadline, despite HTTP200. A bounded socket probe reduced the complete Docker-exec observation to1.521 seconds without relaxing the3 second health limit; all 34 existing synthetic receipts were preserved during recreation. This is an operational probe correction, not a throughput improvement claim.

The benchmark project is separate from the solution. The final command rebuilt that project and its current Application reference; an earlier no-build run used an older copied assembly and was superseded, not counted as current-source evidence.
