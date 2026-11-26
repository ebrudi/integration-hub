# Bounded local performance evidence

Measured 2026-11-26, synthetic data only. Windows 10.0.26300, 12 logical CPUs, 15.8 GiB host RAM; SDK10.0.402/runtime10.0.13; Docker29.9.3/Compose5.7.1. These are short smoke measurements, not production capacity/SLO or availability evidence. Background project services ran throughout; a one-CPU image scanner was also active during HTTP measurements. No global tool changes or large stress load.

## Engine measurements

Command: `dotnet run --project tests/IntegrationHub.Benchmarks --configuration Release --verbosity quiet`. Three warmups per transformation case; sequential bounded loops. Local ignored evidence: `artifacts/phase3-engine-performance.json` (PowerShell5 UTF-16 redirection).

| Scenario | Input bytes | Iterations | Total ms | Observed operations/s | Cumulative managed allocations |
|---|---:|---:|---:|---:|---:|
| XML to JSON |99|300|15.82|18,962|4,367,280 bytes|
| CSV100 rows to JSON |3,184|100|31.71|3,153|8,917,552 bytes|
| JSON100 rows to XML |8,973|100|74.74|1,338|18,554,032 bytes|
| Namespace infoset roundtrip |99|200|7.14|28,006|8,094,496 bytes|
| Large JSON string to XML |250,012|10|40.19|249|18,247,312 bytes|

Three-node no-network workflow,100 runs: empirical p50 0.4065ms, p95 0.6146ms. End-of-run process working set52,469,760 bytes (~50MiB). Allocations above are total managed bytes over each loop, not retained/peak memory. Tiny durations are sensitive to JIT/cache/background noise; no extrapolation to real enterprise messages is justified.

## HTTP, queue and database

Command: `node scripts/phase3-performance.mjs`. Local ignored evidence: `artifacts/phase3-http-performance.json`.

- 20 alternating real dashboard/message-list GETs: empirical p50 8.33ms, p95 24.34ms (nearest-rank order statistics).
- 8 actual XML messages submitted asynchronously with concurrency4, transformed and delivered through RabbitMQ/worker to ERP: all8 Successful after2,596.89ms; observed3.08jobs/s for this small batch. One-second polling granularity contributes to observation time; this is not broker capacity.
- Actual PostgreSQL `EXPLAIN (ANALYZE,BUFFERS,FORMAT JSON)` on the metadata-only latest20-message query: planning1.871ms, execution0.333ms, top plan Limit. Tiny warm local dataset; no general database-performance claim.
- Post-test container memory snapshot: API119.3MiB/512MiB; worker72.1/384; PostgreSQL39.21/512; RabbitMQ99.51/512; web10.18/128; ERP14.25/128; protocol mock36.31/256. These are observations, not peaks or reservations.

API/worker/web/mock have CPU/memory limits, nonroot users, dropped capabilities, read-only roots and no-new-privileges. The performance script uses at most four submit requests concurrently, eight jobs and20 reads. Resource-exhaustion regressions separately verify CSV row/column/cell caps, workflow budgets, schema bounds and XML/EDI limits.

Remaining: sustained throughput, representative large heterogeneous datasets, percentile confidence, peak-memory profiling, query/index behavior at scale, broker failover capacity and production SLO validation.
