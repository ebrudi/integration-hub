# Bounded Phase V performance smoke

Measured 2026-11-26 UTC / 2026-11-27 Europe/Istanbul. These observations are not sustained capacity, production SLOs or cross-version performance comparisons.

## Actual patched-stack API/queue/SQL

The final seven exact patched images ran on a fresh synthetic Compose workspace with isolated networks/volumes and random loopback ports. Twenty sequential dashboard/message reads: median **11.65ms**, p95 **13.89ms**. Eight small XML-to-JSON jobs were submitted with concurrency four, actually consumed by RabbitMQ/worker and delivered successfully to local ERP in **2192.96ms**. The polling granularity is one second; 3.65 observed jobs/second is only this small run.

EXPLAIN ANALYZE for the current bounded message-page query: planning **1.863ms**, execution **0.199ms**, top node Limit. A single Docker stats snapshot showed API176.7MiB/512MiB, worker92.55MiB/384MiB, PostgreSQL50.74MiB/512MiB, RabbitMQ113.2MiB/512MiB, protocol29.57MiB/256MiB, ERP10.86MiB/128MiB and web10.71MiB/128MiB. Snapshot usage is not peak memory. Other local test fixtures were present; hardware was not reserved or benchmark-isolated.

Evidence: ignored artifacts/phase5/final-api-performance.log, native exit0. The script used the isolated context for API, database EXPLAIN and container stats; no main customer payload was benchmarked.

## In-process engine

Current references were rebuilt by dotnet run, using .NET10.0.13 on Windows10.0.26300, 12 logical processors. Working-set snapshot: 52047872 bytes. Warmup and bounded sequential synthetic iterations:

| Scenario | Iterations / input | Observed result |
|---|---|---|
| XML to JSON | 300 / 99 bytes | 9.8111ms total, 30577.61 operations/sec |
| CSV100 rows to JSON | 100 / 3184 bytes | 21.694ms total, 4609.57 operations/sec |
| JSON100 rows to XML | 100 / 8973 bytes | 86.2704ms total, 1159.15 operations/sec |
| Large JSON string to XML | 10 / 250012 bytes | 46.0962ms total, 216.94 operations/sec |
| Three-node workflow without network | 100 | median0.3968ms, p95 0.9006ms |

Evidence: artifacts/phase5/final-engine-performance.log, native exit0. Allocations in raw output are cumulative managed allocation bytes, not retained memory. Networked workflow latency, long-duration load, production hardware and HA capacity are not established.
