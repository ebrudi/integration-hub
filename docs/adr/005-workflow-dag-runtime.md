# ADR 005: Bounded DAG workflows in the modular monolith

Status: accepted locally, 2026-11-26.

Workflow definitions are immutable DAG versions with an explicit whitelist of sixteen node types. A bounded in-process executor records node results and permits only server-controlled local HTTP destinations. Loops, arbitrary expressions/code and user-provided destinations are rejected. A separate additive WorkflowDbContext and migration history avoid coupling workflow evolution to message persistence ownership.

This provides reviewable manual execution without introducing a distributed orchestration platform. Twenty-second runs, concurrency/token/fanout/size/retry limits bound resource use. Long-running scheduling and distributed recovery require a future design. Stale execution recovery observes a grace period greater than the execution budget so a second API instance cannot interrupt live work.
