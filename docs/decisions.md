# Decisions

Short notes on choices that come up in interviews.

**My own small mediator instead of MediatR.** MediatR moved to a commercial license in 2025. The project
needs only `Send` plus pipeline behaviours, which is about 60 lines (`Application/Abstractions/Messaging`).
Writing it also makes the request pipeline easy to explain.

**Shouldly instead of FluentAssertions.** FluentAssertions 8 is commercial; Shouldly is free and reads just as well.

**Refresh token in an HttpOnly cookie, access token in memory.** Scripts on the page can never read the
refresh token, and the short-lived access token (15 minutes) is never written to storage. Refresh tokens
are stored hashed, rotate on every use, and reusing an old one revokes the whole family, because that
only happens if a token was stolen.

**Domain events for history.** The `Ticket` aggregate raises events; handlers write the `TicketEvent`
rows in the same transaction. The history can't drift from what happened, and the controller code stays
small. Each history row has a per-ticket `Sequence` so events saved in the same millisecond keep their order.

**SLA states computed in the domain, checked by a job.** `Ticket.EvaluateSla(now)` decides OnTrack,
AtRisk (80% of the time used) or Breached, and is unit tested with fixed times. A Quartz job calls it
every minute and notifies the assignee when a state changes. `TimeProvider` is injected everywhere, so
tests move the clock instead of waiting.

**Guid v7 ids created in code.** They sort by time (good for SQL Server indexes) and the domain can
create an entity with its id before saving.

**Dashboard cached with HybridCache.** Commands that change tickets implement `IInvalidatesDashboard`,
and a pipeline behaviour clears the company's cache entry after they succeed.

**Localized errors.** Error codes and validation messages come from resx files in English and Arabic,
picked by `Accept-Language`. Every error is a ProblemDetails with a stable `code` the client can use.

**Angular Material instead of PrimeNG.** PrimeNG 22 moved to a commercial license and shows a
license banner without a key. Material is free, maintained by the Angular team, and its M3 theme is
set in one Sass call (`src/material.scss`). Tailwind handles layout and small things like badges; it
loads after Material in the same cascade-layer order, so its utilities can still override sizes.

**Two rate limits on auth.** Endpoints that take a password allow 10 requests a minute per IP. Token
refresh has its own looser limit, because the client refreshes on every page load: with one shared
limit, a user reloading a few pages quickly was signed out. Behind nginx the API reads the client IP
from `X-Forwarded-For`, otherwise every user would share nginx's limit.

**Angular: signals first.** Zoneless change detection, `rxResource` for data loading, `linkedSignal`
for state that resets when inputs change, RxJS only where streams fit (SignalR events, debounced search).
