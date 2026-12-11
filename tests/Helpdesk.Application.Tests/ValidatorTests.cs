using Helpdesk.Application.Features.Auth;
using Helpdesk.Application.Features.Tickets.Commands;
using Helpdesk.Domain.Tickets;

namespace Helpdesk.Application.Tests;

public class ValidatorTests
{
    private static RegisterCompanyCommand Company(string slug = "nile-tech", string password = "Passw0rd!") =>
        new("Nile Tech", slug, "Mahmoud Samir", "admin@nile.test", password);

    [Fact]
    public void Valid_company_registration_passes() =>
        new RegisterCompanyValidator().Validate(Company()).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData("short1A")]   // too short
    [InlineData("alllower1")] // no capital letter
    [InlineData("ALLUPPER1")] // no small letter
    [InlineData("NoDigits!")] // no digit
    public void Weak_passwords_are_rejected(string password)
    {
        var result = new RegisterCompanyValidator().Validate(Company(password: password));

        result.Errors.ShouldContain(e => e.PropertyName == nameof(RegisterCompanyCommand.Password));
    }

    [Theory]
    [InlineData("Nile")]
    [InlineData("ni")]
    [InlineData("nile_tech")]
    public void Bad_slugs_are_rejected(string slug)
    {
        var result = new RegisterCompanyValidator().Validate(Company(slug));

        result.Errors.ShouldContain(e => e.PropertyName == nameof(RegisterCompanyCommand.Slug));
    }

    [Fact]
    public void Ticket_needs_a_subject_and_at_most_five_tags()
    {
        var command = new CreateTicketCommand("", "Details", TicketPriority.Normal, null, ["a", "b", "c", "d", "e", "f"]);

        var result = new CreateTicketValidator().Validate(command);

        result.Errors.Select(e => e.PropertyName).ShouldBe(["Subject", "Tags"], ignoreOrder: true);
    }
}
