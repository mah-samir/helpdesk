using Helpdesk.Domain.Common;
using Helpdesk.Domain.Tickets;
using Helpdesk.Domain.Tickets.Events;
using static Helpdesk.Domain.Tests.TestData;

namespace Helpdesk.Domain.Tests.Tickets;

public class TicketTests
{
    [Fact]
    public void Create_sets_targets_from_the_policy_and_raises_created()
    {
        var ticket = NewTicket();

        ticket.Subject.ShouldBe("Printer down");
        ticket.Status.ShouldBe(TicketStatus.New);
        ticket.FirstResponseDueAt.ShouldBe(Start.AddMinutes(60));
        ticket.ResolutionDueAt.ShouldBe(Start.AddHours(8));
        ticket.SlaState.ShouldBe(SlaState.OnTrack);
        ticket.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<TicketCreated>();
    }

    [Fact]
    public void Tags_are_trimmed_lowercased_and_deduplicated()
    {
        var ticket = NewTicket(TicketPriority.High, " Hardware", "hardware", "VPN", "");

        ticket.Tags.ShouldBe(["hardware", "vpn"]);
    }

    [Fact]
    public void More_than_five_tags_is_rejected()
    {
        var error = Should.Throw<DomainException>(() => NewTicket(TicketPriority.High, "a", "b", "c", "d", "e", "f"));

        error.Code.ShouldBe("ticket.too_many_tags");
    }

    [Fact]
    public void Agent_public_reply_opens_a_new_ticket_and_stops_the_first_response_clock()
    {
        var ticket = NewTicket();

        ticket.AddMessage(AgentId, authorIsAgent: true, "On it", isInternal: false, Start.AddMinutes(10));

        ticket.Status.ShouldBe(TicketStatus.Open);
        ticket.FirstRespondedAt.ShouldBe(Start.AddMinutes(10));
        ticket.CurrentDueAt.ShouldBe(ticket.ResolutionDueAt);
    }

    [Fact]
    public void Internal_note_does_not_count_as_a_response()
    {
        var ticket = NewTicket();

        ticket.AddMessage(AgentId, authorIsAgent: true, "Check the toner", isInternal: true, Start.AddMinutes(10));

        ticket.Status.ShouldBe(TicketStatus.New);
        ticket.FirstRespondedAt.ShouldBeNull();
    }

    [Fact]
    public void Customers_cannot_add_internal_notes()
    {
        var ticket = NewTicket();

        Should.Throw<DomainException>(() => ticket.AddMessage(CustomerId, false, "secret", true, Start))
            .Code.ShouldBe("ticket.notes_agents_only");
    }

    [Fact]
    public void Customer_reply_to_a_pending_ticket_moves_it_back_to_open()
    {
        var ticket = NewTicket();
        ticket.ChangeStatus(TicketStatus.Pending, AgentId, Start.AddMinutes(5));

        ticket.AddMessage(CustomerId, authorIsAgent: false, "Here is the info", isInternal: false, Start.AddMinutes(20));

        ticket.Status.ShouldBe(TicketStatus.Open);
    }

    [Theory]
    [InlineData(TicketStatus.New, TicketStatus.Closed)]
    [InlineData(TicketStatus.Open, TicketStatus.New)]
    [InlineData(TicketStatus.Pending, TicketStatus.Closed)]
    public void Invalid_status_changes_are_rejected(TicketStatus from, TicketStatus to)
    {
        var ticket = NewTicket();
        if (from != TicketStatus.New)
        {
            ticket.ChangeStatus(from, AgentId, Start);
        }

        Should.Throw<DomainException>(() => ticket.ChangeStatus(to, AgentId, Start))
            .Code.ShouldBe("ticket.invalid_status_change");
    }

    [Fact]
    public void Closed_tickets_cannot_be_changed()
    {
        var ticket = NewTicket();
        ticket.ChangeStatus(TicketStatus.Resolved, AgentId, Start.AddHours(1));
        ticket.ChangeStatus(TicketStatus.Closed, AgentId, Start.AddHours(2));

        Should.Throw<DomainException>(() => ticket.AddMessage(AgentId, true, "hi", false, Start.AddHours(3)))
            .Code.ShouldBe("ticket.closed");
        ticket.ClosedAt.ShouldBe(Start.AddHours(2));
    }

    [Fact]
    public void Reopening_a_resolved_ticket_restarts_sla_tracking()
    {
        var ticket = NewTicket();
        ticket.ChangeStatus(TicketStatus.Resolved, AgentId, Start.AddMinutes(30));
        ticket.SlaState.ShouldBe(SlaState.Stopped);

        ticket.ChangeStatus(TicketStatus.Open, CustomerId, Start.AddMinutes(55));

        ticket.ResolvedAt.ShouldBeNull();
        ticket.SlaState.ShouldBe(SlaState.AtRisk); // 55 of 60 minutes used, still no first response
    }

    [Fact]
    public void Changing_priority_recalculates_targets_from_creation_time()
    {
        var ticket = NewTicket();

        ticket.ChangePriority(TicketPriority.Urgent, Policy(TicketPriority.Urgent), AgentId, Start.AddMinutes(5));

        ticket.FirstResponseDueAt.ShouldBe(Start.AddMinutes(30));
        ticket.ResolutionDueAt.ShouldBe(Start.AddHours(4));
    }

    [Fact]
    public void Assigning_the_same_agent_twice_raises_one_event()
    {
        var ticket = NewTicket();
        ticket.ClearDomainEvents();

        ticket.Assign(AgentId, AgentId, Start);
        ticket.Assign(AgentId, AgentId, Start);

        ticket.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<TicketAssigned>();
    }
}
