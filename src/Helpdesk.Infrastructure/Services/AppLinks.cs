using Helpdesk.Application.Abstractions.Services;
using Microsoft.Extensions.Options;

namespace Helpdesk.Infrastructure.Services;

public sealed class AppOptions
{
    public const string Section = "App";

    /// <summary>Where the Angular app runs, used to build links in emails.</summary>
    public string ClientUrl { get; init; } = "http://localhost:4200";
}

internal sealed class AppLinks(IOptions<AppOptions> options) : IAppLinks
{
    private string Base => options.Value.ClientUrl.TrimEnd('/');

    public string AcceptInvitation(string token) => $"{Base}/accept-invite?token={Uri.EscapeDataString(token)}";

    public string Ticket(Guid ticketId) => $"{Base}/tickets/{ticketId}";
}
