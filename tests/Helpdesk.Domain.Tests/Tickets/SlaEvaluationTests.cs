using Helpdesk.Domain.Tickets;
using Helpdesk.Domain.Tickets.Events;
using static Helpdesk.Domain.Tests.TestData;

namespace Helpdesk.Domain.Tests.Tickets;

public class SlaEvaluationTests
{
    [Theory]
    [InlineData(10, SlaState.OnTrack)]
    [InlineData(47, SlaState.OnTrack)]
    [InlineData(48, SlaState.AtRisk)]  // 80% of the 60 minute first response target
    [InlineData(59, SlaState.AtRisk)]
    [InlineData(60, SlaState.Breached)]
    public void First_response_state_follows_elapsed_time(int minutes, SlaState expected)
    {
        var ticket = NewTicket();

        ticket.EvaluateSla(Start.AddMinutes(minutes));

        ticket.SlaState.ShouldBe(expected);
    }

    [Fact]
    public void After_first_response_the_resolution_target_applies()
    {
        var ticket = NewTicket();
        ticket.AddMessage(AgentId, true, "On it", false, Start.AddMinutes(30));

        ticket.EvaluateSla(Start.AddMinutes(90)).ShouldBeFalse();
        ticket.SlaState.ShouldBe(SlaState.OnTrack);

        ticket.EvaluateSla(Start.AddHours(8));
        ticket.SlaState.ShouldBe(SlaState.Breached);
    }

    [Fact]
    public void Breach_time_is_kept_after_the_ticket_is_resolved()
    {
        var ticket = NewTicket();
        ticket.EvaluateSla(Start.AddMinutes(61));

        ticket.ChangeStatus(TicketStatus.Resolved, AgentId, Start.AddMinutes(90));

        ticket.SlaState.ShouldBe(SlaState.Stopped);
        ticket.SlaBreachedAt.ShouldBe(Start.AddMinutes(61));
    }

    [Fact]
    public void Resolved_tickets_are_not_evaluated()
    {
        var ticket = NewTicket();
        ticket.ChangeStatus(TicketStatus.Resolved, AgentId, Start.AddMinutes(5));

        ticket.EvaluateSla(Start.AddDays(10)).ShouldBeFalse();
        ticket.SlaState.ShouldBe(SlaState.Stopped);
    }

    [Fact]
    public void A_state_change_raises_one_event_and_repeats_raise_none()
    {
        var ticket = NewTicket();
        ticket.ClearDomainEvents();

        ticket.EvaluateSla(Start.AddMinutes(50)).ShouldBeTrue();
        ticket.EvaluateSla(Start.AddMinutes(55)).ShouldBeFalse();

        var changed = ticket.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<TicketSlaStateChanged>();
        changed.To.ShouldBe(SlaState.AtRisk);
    }
}
