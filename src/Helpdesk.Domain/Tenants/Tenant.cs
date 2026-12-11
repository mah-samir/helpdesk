using System.Text.RegularExpressions;
using Helpdesk.Domain.Common;

namespace Helpdesk.Domain.Tenants;

/// <summary>A company using the helpdesk. Every tenant-owned row points back to one of these.</summary>
public sealed partial class Tenant : Entity
{
    private Tenant() { } // EF Core

    public string Name { get; private set; } = string.Empty;

    /// <summary>URL-friendly name used for the customer portal, for example "acme-support".</summary>
    public string Slug { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Next human-friendly ticket number for this company. EF Core treats it as a concurrency token,
    /// so two tickets created at the same moment can never get the same number.
    /// </summary>
    public int NextTicketNumber { get; private set; } = 1;

    public static Tenant Create(string name, string slug, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("tenant.name_required", "Company name is required.");
        }

        if (!SlugPattern().IsMatch(slug))
        {
            throw new DomainException("tenant.slug_invalid", "Slug may only contain lowercase letters, digits and dashes.");
        }

        return new Tenant { Name = name.Trim(), Slug = slug, CreatedAt = now };
    }

    public int IssueTicketNumber() => NextTicketNumber++;

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();
}
