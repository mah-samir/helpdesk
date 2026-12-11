using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Features.Sla;
using Helpdesk.Application.Features.Tickets;
using Helpdesk.Domain.Tickets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Api.IntegrationTests;

/// <summary>
/// Moves the clock forward, so it gets its own API and database instead of sharing the collection's.
/// </summary>
public sealed class SlaTests(HelpdeskApiFactory factory) : IClassFixture<HelpdeskApiFactory>
{
    [Fact]
    public async Task Sla_check_marks_tickets_at_risk_then_breached_and_emails_the_assignee()
    {
        var admin = await ApiClient.RegisterCompanyAsync(factory);
        var ticket = await admin.PostAsync<TicketSummaryDto>("/api/tickets", new { subject = "Payroll export fails", description = "Since this morning", priority = "Urgent", tags = Array.Empty<string>() });
        await admin.PutAsync<TicketSummaryDto>($"/api/tickets/{ticket.Id}/assignee", new { assigneeId = admin.Session!.User.Id });

        // Urgent tickets need a first response within 30 minutes. After 25 minutes it's at risk...
        factory.Clock.Advance(TimeSpan.FromMinutes(25));
        await RunSlaCheckAsync();
        (await LoadAsync(ticket.Id)).SlaState.ShouldBe(SlaState.AtRisk);

        // ...and after 31 minutes it's breached, and the assignee gets an email.
        factory.Clock.Advance(TimeSpan.FromMinutes(6));
        await RunSlaCheckAsync();
        var breached = await LoadAsync(ticket.Id);
        breached.SlaState.ShouldBe(SlaState.Breached);
        breached.SlaBreachedAt.ShouldNotBeNull();
        factory.Emails.Sent.ShouldContain(m => m.To == admin.Session.User.Email && m.Subject.Contains($"#{ticket.Number}"));

        var history = await factory.Services.CreateScope().ServiceProvider.GetRequiredService<IApplicationDbContext>()
            .TicketEvents.IgnoreQueryFilters().Where(e => e.TicketId == ticket.Id && e.Type == TicketEventType.SlaStateChanged).CountAsync();
        history.ShouldBe(2);
    }

    private async Task RunSlaCheckAsync()
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new EvaluateSlaCommand());
    }

    private async Task<Ticket> LoadAsync(Guid id)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        return await db.Tickets.IgnoreQueryFilters().AsNoTracking().SingleAsync(t => t.Id == id);
    }
}
