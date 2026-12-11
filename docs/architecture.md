# Architecture

## Containers

```mermaid
flowchart LR
  browser["Browser<br/>Angular 22 + Material"]
  subgraph docker["docker compose"]
    web["web<br/>nginx: static files,<br/>proxies /api and /hubs"]
    api["api<br/>ASP.NET Core 10<br/>REST + SignalR + Quartz"]
    sql[("sqlserver<br/>SQL Server 2022")]
    mail["mailpit<br/>catches all email"]
  end
  browser -- "HTTPS / WebSocket" --> web
  web -- "/api, /hubs" --> api
  api -- "EF Core" --> sql
  api -- "SMTP" --> mail
```

The browser only ever talks to one origin (nginx), so the refresh-token cookie is first-party and
SignalR's WebSocket needs no CORS.

## Layers in the API

```mermaid
flowchart TB
  Api["Helpdesk.Api<br/>controllers, SignalR hub, auth setup,<br/>exception handler, rate limits"]
  Infra["Helpdesk.Infrastructure<br/>EF Core, Identity, JWT, Quartz job,<br/>SMTP email, caching"]
  App["Helpdesk.Application<br/>commands and queries, validators,<br/>pipeline behaviours, event handlers"]
  Domain["Helpdesk.Domain<br/>Ticket, SLA rules, status flow,<br/>domain events (no dependencies)"]
  Api --> App
  Api --> Infra
  Infra --> App
  App --> Domain
```

Dependencies point inwards. The Application layer defines interfaces (`IApplicationDbContext`,
`IIdentityService`, `IEmailSender`, `IRealtimeNotifier`) and the outer layers implement them.

## What happens when an agent replies to a ticket

```mermaid
sequenceDiagram
  participant UI as Angular
  participant C as TicketsController
  participant M as Mediator pipeline
  participant H as AddTicketMessageHandler
  participant D as Ticket (domain)
  participant DB as AppDbContext
  participant EH as Event handlers
  participant Hub as SignalR

  UI->>C: POST /api/tickets/{id}/messages
  C->>M: AddTicketMessageCommand
  M->>M: validate (FluentValidation)
  M->>H: handle
  H->>D: AddMessage(...)
  D-->>D: first agent reply: records first response, New -> Open
  D-->>D: raises MessageAdded, StatusChanged events
  H->>DB: SaveChangesAsync
  DB->>EH: dispatch domain events (same transaction)
  EH->>DB: add TicketEvent history rows
  DB->>DB: commit
  EH->>Hub: TicketChanged / MessageAdded to the ticket and company groups
  M-->>M: invalidate the dashboard cache
  C-->>UI: 200 with the new message
```

## Tenant isolation, three layers deep

1. Every tenant-owned row has a `TenantId`, taken from the signed-in user's token, never from the request body.
2. EF Core global query filters add `WHERE TenantId = @current` to every query.
3. `SaveChanges` refuses to write a row for another tenant, in case a handler has a bug.

Integration tests check that company A gets a 404 for company B's ticket.
