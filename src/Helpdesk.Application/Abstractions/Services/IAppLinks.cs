namespace Helpdesk.Application.Abstractions.Services;

/// <summary>Builds links into the web app, for emails.</summary>
public interface IAppLinks
{
    string AcceptInvitation(string token);

    string Ticket(Guid ticketId);
}
