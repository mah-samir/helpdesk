using Helpdesk.Domain.Auth;
using Helpdesk.Domain.Common;
using Helpdesk.Domain.Sla;
using Helpdesk.Domain.Tenants;
using Helpdesk.Domain.Tickets;
using static Helpdesk.Domain.Tests.TestData;

namespace Helpdesk.Domain.Tests.Auth;

public class AuthEntityTests
{
    [Fact]
    public void Refresh_token_is_inactive_once_revoked_or_expired()
    {
        var token = RefreshToken.Issue(CustomerId, Guid.NewGuid(), "hash", Start, TimeSpan.FromDays(7));

        token.IsActive(Start.AddDays(1)).ShouldBeTrue();
        token.IsActive(Start.AddDays(7)).ShouldBeFalse();

        token.Revoke(Start.AddHours(1), replacedByHash: "next");
        token.IsActive(Start.AddDays(1)).ShouldBeFalse();
        token.ReplacedByHash.ShouldBe("next");
    }

    [Fact]
    public void Invitation_can_be_accepted_once_within_seven_days()
    {
        var invitation = Invitation.Create(TenantId, "sara@example.com", "hash", AgentId, Start);

        invitation.CanBeAccepted(Start.AddDays(8)).ShouldBeFalse();

        invitation.Accept(Start.AddDays(1));
        Should.Throw<DomainException>(() => invitation.Accept(Start.AddDays(2))).Code.ShouldBe("invitation.invalid");
    }

    [Theory]
    [InlineData("acme")]
    [InlineData("nile-tech-2")]
    public void Valid_slugs_are_accepted(string slug) => Tenant.Create("Acme", slug, Start).Slug.ShouldBe(slug);

    [Theory]
    [InlineData("Acme")]
    [InlineData("-acme")]
    [InlineData("acme corp")]
    public void Invalid_slugs_are_rejected(string slug) =>
        Should.Throw<DomainException>(() => Tenant.Create("Acme", slug, Start)).Code.ShouldBe("tenant.slug_invalid");

    [Fact]
    public void Ticket_numbers_increase_per_company()
    {
        var tenant = Tenant.Create("Acme", "acme", Start);

        tenant.IssueTicketNumber().ShouldBe(1);
        tenant.IssueTicketNumber().ShouldBe(2);
    }

    [Fact]
    public void Sla_resolution_target_cannot_be_shorter_than_first_response()
    {
        Should.Throw<DomainException>(() => SlaPolicy.Create(TenantId, TicketPriority.Low, 60, 30))
            .Code.ShouldBe("sla.resolution_before_response");
    }
}
