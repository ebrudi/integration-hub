# ADR 001 — Modular monolith and independent worker
Status: accepted, 2026-11-26.

Use .NET 10 with Domain, Application, Infrastructure, API and Worker projects. PostgreSQL is the durable source of truth. Keep transformations bounded and deterministic; mapping rules are data, never arbitrary executable expressions. Angular calls the API through a same-origin reverse proxy. RabbitMQ provides asynchronous delivery; persisted message state must remain recoverable if broker delivery fails. Redis is not justified for the MVP.

A single deployable API reduces operational complexity. The worker is independent to isolate processing and retry. Future connectors must explicitly constrain destinations; never accept arbitrary network URLs as a connection test.
