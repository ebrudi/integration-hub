# ADR 002 — Development deployment and connector boundary
Status: accepted, 2026-11-26.

Compose is a local Development demonstration, with explicit synthetic credentials and loopback API/UI ports. PostgreSQL, RabbitMQ and mock ERP have no host-published ports. Persistent named volumes preserve data across restart; Stop.ps1 does not delete volumes. Environment overrides are supported without storing actual secrets in Git.

The only initial delivery destination is an operator-configured ERP URL. Users cannot supply arbitrary hosts or run general network probes. Mock ERP requires stable idempotency keys and returns the same receipt for duplicate requests. Mock state is in-memory and deliberately not a production ledger.

Default demo credentials never authorize production deployment. Angular uses the same-origin Nginx /api reverse proxy and holds access tokens in memory. CSRF exposure is reduced by explicit Bearer headers instead of automatically sent authentication cookies. XSS must still be prevented and browser security headers applied.
