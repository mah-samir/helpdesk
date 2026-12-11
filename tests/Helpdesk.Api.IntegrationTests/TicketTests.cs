using System.Net;
using Helpdesk.Application.Common;
using Helpdesk.Application.Features.Categories;
using Helpdesk.Application.Features.Dashboard;
using Helpdesk.Application.Features.Tickets;
using Helpdesk.Domain.Tickets;

namespace Helpdesk.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class TicketTests(HelpdeskApiFactory factory)
{
    [Fact]
    public async Task Customer_and_agent_can_take_a_ticket_from_new_to_closed()
    {
        var admin = await ApiClient.RegisterCompanyAsync(factory);
        var customer = await ApiClient.RegisterCustomerAsync(factory, admin.Session!.User.TenantSlug);

        var ticket = await customer.PostAsync<TicketSummaryDto>("/api/tickets", NewTicket("VPN keeps dropping"));
        ticket.Number.ShouldBe(1);
        ticket.Status.ShouldBe(TicketStatus.New);

        // The agent sees it in the queue, takes it and answers.
        var queue = await admin.GetAsync<PagedResult<TicketSummaryDto>>("/api/tickets?assignee=unassigned");
        queue.Items.ShouldContain(t => t.Id == ticket.Id);
        await admin.PutAsync<TicketSummaryDto>($"/api/tickets/{ticket.Id}/assignee", new { assigneeId = admin.Session.User.Id });
        await admin.PostAsync<TicketMessageDto>($"/api/tickets/{ticket.Id}/messages", new { body = "Which office are you in?", isInternal = false });
        await admin.PostAsync<TicketMessageDto>($"/api/tickets/{ticket.Id}/messages", new { body = "Probably the router again", isInternal = true });
        await admin.PutAsync<TicketSummaryDto>($"/api/tickets/{ticket.Id}/status", new { status = "Pending" });

        // The customer answers, which puts the ticket back in the queue.
        await customer.PostAsync<TicketMessageDto>($"/api/tickets/{ticket.Id}/messages", new { body = "Cairo office", isInternal = false });
        var afterReply = await customer.GetAsync<TicketDetailsDto>($"/api/tickets/{ticket.Id}");
        afterReply.Summary.Status.ShouldBe(TicketStatus.Open);

        // Customers never see internal notes or the history.
        afterReply.Messages.ShouldNotContain(m => m.IsInternal);
        afterReply.Messages.Count.ShouldBe(2);
        afterReply.History.ShouldBeEmpty();

        await admin.PutAsync<TicketSummaryDto>($"/api/tickets/{ticket.Id}/status", new { status = "Resolved" });
        var closed = await admin.PutAsync<TicketSummaryDto>($"/api/tickets/{ticket.Id}/status", new { status = "Closed" });
        closed.Status.ShouldBe(TicketStatus.Closed);

        var details = await admin.GetAsync<TicketDetailsDto>($"/api/tickets/{ticket.Id}");
        details.Messages.Count.ShouldBe(3);
        details.FirstRespondedAt.ShouldNotBeNull();
        details.History.Select(e => e.Type).ShouldBe(
        [
            TicketEventType.Created,
            TicketEventType.Assigned,
            TicketEventType.Replied,
            TicketEventType.StatusChanged, // New -> Open on the first reply
            TicketEventType.NoteAdded,
            TicketEventType.StatusChanged, // Open -> Pending
            TicketEventType.Replied,
            TicketEventType.StatusChanged, // Pending -> Open
            TicketEventType.StatusChanged, // Open -> Resolved
            TicketEventType.StatusChanged, // Resolved -> Closed
        ]);

        // The customer was emailed about the agent's public reply only.
        factory.Emails.Sent.Count(m => m.To == customer.Session!.User.Email).ShouldBe(1);

        var dashboard = await admin.GetAsync<DashboardDto>("/api/dashboard");
        dashboard.ByStatus.Single(s => s.Status == TicketStatus.Closed).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Companies_cannot_see_each_others_tickets()
    {
        var companyA = await ApiClient.RegisterCompanyAsync(factory);
        var companyB = await ApiClient.RegisterCompanyAsync(factory);
        var ticketA = await companyA.PostAsync<TicketSummaryDto>("/api/tickets", NewTicket("Secret A"));

        // Reading, replying and changing a ticket from another company all look like it doesn't exist.
        (await companyB.Http.GetAsync($"/api/tickets/{ticketA.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await companyB.SendAsync(HttpMethod.Post, $"/api/tickets/{ticketA.Id}/messages", new { body = "hi", isInternal = false }))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await companyB.SendAsync(HttpMethod.Put, $"/api/tickets/{ticketA.Id}/status", new { status = "Resolved" }))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var queueB = await companyB.GetAsync<PagedResult<TicketSummaryDto>>("/api/tickets");
        queueB.Items.ShouldBeEmpty();

        // Ticket numbers are counted per company.
        var ticketB = await companyB.PostAsync<TicketSummaryDto>("/api/tickets", NewTicket("First in B"));
        ticketB.Number.ShouldBe(1);
    }

    [Fact]
    public async Task Customers_only_see_their_own_tickets()
    {
        var admin = await ApiClient.RegisterCompanyAsync(factory);
        var alice = await ApiClient.RegisterCustomerAsync(factory, admin.Session!.User.TenantSlug);
        var bob = await ApiClient.RegisterCustomerAsync(factory, admin.Session.User.TenantSlug);
        var aliceTicket = await alice.PostAsync<TicketSummaryDto>("/api/tickets", NewTicket("Alice's laptop"));

        (await bob.Http.GetAsync($"/api/tickets/{aliceTicket.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await bob.GetAsync<PagedResult<TicketSummaryDto>>("/api/tickets/mine")).Items.ShouldBeEmpty();
        (await alice.GetAsync<PagedResult<TicketSummaryDto>>("/api/tickets/mine")).Items.ShouldHaveSingleItem();

        // A customer can't add an internal note to their own ticket either.
        var note = await alice.SendAsync(HttpMethod.Post, $"/api/tickets/{aliceTicket.Id}/messages", new { body = "x", isInternal = true });
        note.IsSuccessStatusCode.ShouldBeFalse();
    }

    [Fact]
    public async Task Queue_filters_by_status_priority_and_search()
    {
        var admin = await ApiClient.RegisterCompanyAsync(factory);
        await admin.PostAsync<TicketSummaryDto>("/api/tickets", NewTicket("Printer jam", "Low"));
        var urgent = await admin.PostAsync<TicketSummaryDto>("/api/tickets", NewTicket("Server is down", "Urgent"));

        var byPriority = await admin.GetAsync<PagedResult<TicketSummaryDto>>("/api/tickets?priority=Urgent");
        byPriority.Items.ShouldHaveSingleItem().Id.ShouldBe(urgent.Id);

        var bySearch = await admin.GetAsync<PagedResult<TicketSummaryDto>>("/api/tickets?search=printer");
        bySearch.Items.ShouldHaveSingleItem().Subject.ShouldBe("Printer jam");

        var byNumber = await admin.GetAsync<PagedResult<TicketSummaryDto>>($"/api/tickets?search=%23{urgent.Number}");
        byNumber.Items.ShouldHaveSingleItem().Id.ShouldBe(urgent.Id);
    }

    [Fact]
    public async Task Invalid_status_change_returns_a_translatable_error_code()
    {
        var admin = await ApiClient.RegisterCompanyAsync(factory);
        var ticket = await admin.PostAsync<TicketSummaryDto>("/api/tickets", NewTicket("Monitor flickers"));

        var response = await admin.SendAsync(HttpMethod.Put, $"/api/tickets/{ticket.Id}/status", new { status = "Closed" });

        var problem = await response.ShouldFailWithAsync(HttpStatusCode.UnprocessableEntity);
        problem.Code.ShouldBe("ticket.invalid_status_change");
    }

    [Fact]
    public async Task Categories_from_another_company_are_rejected()
    {
        var companyA = await ApiClient.RegisterCompanyAsync(factory);
        var companyB = await ApiClient.RegisterCompanyAsync(factory);
        var categoryOfA = (await companyA.GetAsync<List<CategoryDto>>("/api/categories"))[0];

        var response = await companyB.SendAsync(HttpMethod.Post, "/api/tickets", NewTicket("Hmm") with { categoryId = (Guid?)categoryOfA.Id });

        response.IsSuccessStatusCode.ShouldBeFalse();
    }

    private static NewTicketRequest NewTicket(string subject, string priority = "Normal") =>
        new(subject, "Details of the problem", priority, null, ["test"]);

    private sealed record NewTicketRequest(string subject, string description, string priority, Guid? categoryId, string[] tags);
}
