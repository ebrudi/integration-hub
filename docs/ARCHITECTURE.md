# Architecture

```mermaid
flowchart LR
  Browser[Angular workspace] --> Proxy[Nginx same origin]
  Proxy --> API[ASP.NET Core API]
  API --> Application
  Application --> Domain
  API --> Infrastructure
  Infrastructure --> DB[(PostgreSQL)]
  Infrastructure --> MQ[RabbitMQ]
  Worker[Background worker] --> DB
  Worker --> MQ
  Worker --> ERP[Local synthetic ERP]
```

See ADRs for decisions. Diagram shows intended MVP boundaries; implemented transport behavior and verification are recorded in PROJECT_STATUS and TEST_REPORT. No external business system or paid service is required.

## Environment audit
2026-11-26: empty Git repository; SDK 10.0.402; Node 20.18.0; Docker Engine 29.9.3; Compose 5.7.1. Docker executable is installed but absent from PATH, so scripts resolve its known installation path without modifying user settings. Listening host ports were inspected; selected application ports 5180 and 4280 were free. Database/broker remain internal to Docker unless expressly required.

## Compatibility references
- https://angular.dev/reference/versions
- https://dotnet.microsoft.com/en-us/platform/support/policy

Use container Node 22 for Angular 21 because host Node 20.18 does not satisfy its supported minimum. Package lock files record resolved versions. License approval remains pending; no project license is granted by this repository yet.
