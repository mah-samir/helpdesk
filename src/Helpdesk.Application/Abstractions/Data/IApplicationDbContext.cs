using Helpdesk.Domain.Auth;
using Helpdesk.Domain.Categories;
using Helpdesk.Domain.Sla;
using Helpdesk.Domain.Tenants;
using Helpdesk.Domain.Tickets;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Abstractions.Data;

/// <summary>
/// The database as handlers see it. Tenant-owned sets are already filtered to the current company.
/// Handlers use LINQ directly instead of a repository per entity; EF Core is already a unit of work.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Tenant> Tenants { get; }

    DbSet<Ticket> Tickets { get; }

    DbSet<TicketMessage> TicketMessages { get; }

    DbSet<TicketEvent> TicketEvents { get; }

    DbSet<Category> Categories { get; }

    DbSet<SlaPolicy> SlaPolicies { get; }

    DbSet<Invitation> Invitations { get; }

    DbSet<RefreshToken> RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Runs <paramref name="work"/> in a database transaction that commits only if it succeeds.</summary>
    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken = default);
}
