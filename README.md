# Helpdesk

A multi-tenant support ticketing system in English and Arabic. Companies sign up, invite their agents,
and work a shared ticket queue with SLA deadlines and live updates; their customers open and follow
tickets on the company's own portal.

Built with **ASP.NET Core 10**, **EF Core and SQL Server**, **SignalR**, **Quartz.NET** and **Angular 22**.

![Ticket queue](docs/screenshots/queue.png)

## Live demo

**Link coming soon.** Every password is `Demo1234`.

| Role | Email | Where to sign in |
|---|---|---|
| Admin | admin@demo.test | `/login` |
| Agent | omar@demo.test | `/login` |
| Customer | customer@demo.test | `/portal/nile-coffee` |

It runs on free hosting, so the first visit after a quiet spell can take about a minute to wake up.
Everyone shares the same demo company. How it's hosted: [docs/deploy.md](docs/deploy.md).

## Run it locally

```bash
docker compose up --build
```

| What | Where |
|---|---|
| Web app | http://localhost:8080 |
| API docs (Scalar) | http://localhost:8080/scalar |
| Mailpit (every email the app sends) | http://localhost:8025 |

A demo company, Nile Coffee Roasters, is created on first start. Every password is `Demo1234`.

| Role | Email | Where to sign in |
|---|---|---|
| Admin | admin@demo.test | http://localhost:8080/login |
| Agent | omar@demo.test | http://localhost:8080/login |
| Customer | customer@demo.test | http://localhost:8080/portal/nile-coffee |

## Features

- **Companies, agents and customers.** A company signs up and becomes an admin; agents join by an
  emailed invitation link; customers register on the company's portal.
- **Ticket workflow.** New → Open → Pending → Resolved → Closed, with invalid moves rejected in the
  domain. Public replies and internal notes, assignment, priorities, categories and tags.
- **Full history.** Every change is recorded from domain events and shown as a timeline.
- **SLA deadlines.** Per-priority targets for first response and resolution. A background job marks
  tickets at risk at 80% of the time and breached after it, and emails the assigned agent.
- **Live updates.** New tickets, replies and status changes appear without a refresh (SignalR).
- **Dashboard.** Open tickets by status, SLA breach rate, average first response, load per agent.
- **Arabic and English.** The whole UI flips to right-to-left, and API errors come back in the
  user's language.
- **Tenant isolation.** One deployment serves many companies; each sees only its own data.

| Ticket page | Arabic, right to left |
|---|---|
| ![Ticket](docs/screenshots/ticket.png) | ![Arabic](docs/screenshots/queue-arabic.png) |
| **Dashboard** | **Customer portal** |
| ![Dashboard](docs/screenshots/dashboard.png) | ![Portal](docs/screenshots/customer-portal.png) |

## How it's built

```
src/
  Helpdesk.Domain/          Ticket aggregate, status rules, SLA evaluation, domain events. No dependencies.
  Helpdesk.Application/     Commands and queries by feature, validators, pipeline behaviours, event handlers.
  Helpdesk.Infrastructure/  EF Core, ASP.NET Core Identity, JWT, Quartz job, SMTP email.
  Helpdesk.Api/             Controllers, SignalR hub, auth setup, ProblemDetails, rate limiting.
tests/
  Helpdesk.Domain.Tests/          Status flow and SLA rules with fixed clocks.
  Helpdesk.Application.Tests/     Validators and the validation pipeline.
  Helpdesk.Api.IntegrationTests/  Real SQL Server in Docker (Testcontainers): auth, tenant isolation, ticket flow, SLA job.
client/                     Angular 22: standalone components, signals, zoneless, Angular Material, Tailwind, Transloco.
```

More detail:

- [Architecture](docs/architecture.md): containers, layers, the life of a reply, tenant isolation.
- [Decisions](docs/decisions.md): why a home-made mediator, cookie refresh tokens, domain events for history and more.

### Security in short

- Short-lived JWT access tokens kept in memory; refresh tokens in an HttpOnly cookie, stored hashed,
  rotated on every use, with the whole family revoked if an old one is reused.
- Role policies plus a resource check that a ticket belongs to the caller's company and, for
  customers, to them.
- Tenant filter on every query, and a save-time guard against writing another company's rows.
- Rate limiting on sign-in and sign-up (and a looser one on token refresh); account lockout after repeated failures.

## Running without Docker

You need the .NET 10 SDK, Node 22 and a SQL Server.

```bash
# Start SQL Server and Mailpit only
docker compose up -d sqlserver mailpit

# API on http://localhost:5080 (migrates and seeds the demo company on start)
dotnet run --project src/Helpdesk.Api --urls http://localhost:5080

# Angular on http://localhost:4200, proxying /api and /hubs to the API
cd client && npm ci && npm start
```

## Tests

```bash
dotnet test                 # domain, application and integration tests (integration tests need Docker)
cd client
npx ng test --watch=false   # Angular unit tests (Vitest)
npx ng lint
```

GitHub Actions runs all of them on every push and pull request (`.github/workflows/ci.yml`).
