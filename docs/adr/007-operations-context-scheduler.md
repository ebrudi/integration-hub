# ADR 007: Additive operations context and bounded scheduler

Status: accepted for local beta, 2026-11-26.

Schema versions, schedules, schedule runs and retention preview settings use an additive OperationsDbContext in the existing PostgreSQL database, with an independent migration history. Existing Hub and Workflow migrations/data are preserved. Names are immutable version groups; mapping/workflow associations reference validated immutable versions.

The API hosts a five-second scheduling poll so manual and scheduled runs share the same WorkflowEngine, execution records, audit and four-run concurrency limit. Interval scheduling is 60..86400 seconds. Cron is a documented numeric five-field subset, evaluated against UTC instants in an explicit timezone, with a bounded 366-day search. DST gaps are skipped; repeated wall-clock instants can both occur. Missed periods coalesce rather than generating unlimited catch-up work.

PostgreSQL row locks/SKIP LOCKED and a 90-second lease prevent competing claims. Lease creation follows the row lock; at least 30 seconds must remain before execution starts. Completion is fenced by the claimed lease value, so an old run cannot clear a newer claim. Expired runs are retained as Interrupted on recovery. This is bounded local scheduling, not distributed exactly-once business execution.

Retention settings are persisted and auditable but preview-only. No deletion is performed. Production retention jobs, long-running orchestration, calendar extensions and independent scheduler service deployment require further design.
