using Helpdesk.Api.Infrastructure;
using Helpdesk.Application.Common;
using Helpdesk.Application.Features.Tickets;
using Helpdesk.Domain.Tickets;

namespace Helpdesk.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class DemoDataTests(HelpdeskApiFactory factory)
{
    [Fact]
    public async Task Demo_data_gives_a_working_company_and_can_run_twice()
    {
        await factory.Services.SeedDemoDataAsync();
        await factory.Services.SeedDemoDataAsync(); // Second run finds the company and does nothing.

        var admin = ApiClient.Anonymous(factory);
        await admin.SignInAsync("/api/auth/login", new { email = "admin@demo.test", password = DemoDataSeeder.Password });

        var queue = await admin.GetAsync<PagedResult<TicketSummaryDto>>("/api/tickets?pageSize=50");
        queue.TotalCount.ShouldBe(4); // The queue hides closed tickets unless asked.
        queue.Items.ShouldContain(t => t.Status == TicketStatus.Pending && t.Priority == TicketPriority.Urgent);

        var closedTickets = await admin.GetAsync<PagedResult<TicketSummaryDto>>("/api/tickets?status=Closed");
        var closed = closedTickets.Items.ShouldHaveSingleItem();
        var details = await admin.GetAsync<TicketDetailsDto>($"/api/tickets/{closed.Id}");
        // The agent's first reply opens the ticket; then it is resolved and closed.
        details.History.Select(e => e.Type).ShouldBe(
        [
            TicketEventType.Created,
            TicketEventType.Assigned,
            TicketEventType.Replied,
            TicketEventType.StatusChanged,
            TicketEventType.StatusChanged,
            TicketEventType.StatusChanged,
        ]);
        details.History.Where(e => e.Type == TicketEventType.StatusChanged).Select(e => e.ToValue)
            .ShouldBe(["Open", "Resolved", "Closed"]);

        var customer = ApiClient.Anonymous(factory);
        await customer.SignInAsync("/api/auth/login", new { email = "customer@demo.test", password = DemoDataSeeder.Password });
        var mine = await customer.GetAsync<PagedResult<TicketSummaryDto>>("/api/tickets/mine");
        mine.TotalCount.ShouldBe(3);
    }
}
