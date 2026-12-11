using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Exceptions;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Identity;

internal sealed class IdentityService(UserManager<AppUser> users, AppDbContext db, TimeProvider clock) : IIdentityService
{
    public async Task<UserAccount> CreateUserAsync(Guid tenantId, string email, string fullName, string password, string role, CancellationToken cancellationToken)
    {
        var user = new AppUser
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            UserName = email.Trim(),
            Email = email.Trim(),
            FullName = fullName.Trim(),
            CreatedAt = clock.GetUtcNow(),
        };

        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            throw ToValidationException(created);
        }

        var addedRole = await users.AddToRoleAsync(user, role);
        if (!addedRole.Succeeded)
        {
            throw new InvalidOperationException($"Could not add role {role}: {string.Join(", ", addedRole.Errors.Select(e => e.Code))}");
        }

        return new UserAccount(user.Id, tenantId, user.Email, user.FullName, role);
    }

    public async Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var normalized = users.NormalizeEmail(email.Trim());
        return (await Accounts().FirstOrDefaultAsync(a => a.NormalizedEmail == normalized, cancellationToken))?.ToAccount();
    }

    public async Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        (await Accounts().FirstOrDefaultAsync(a => a.Id == userId, cancellationToken))?.ToAccount();

    public async Task<PasswordCheckResult> CheckPasswordAsync(Guid userId, string password)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return PasswordCheckResult.Failed;
        }

        if (await users.IsLockedOutAsync(user))
        {
            return PasswordCheckResult.LockedOut;
        }

        if (await users.CheckPasswordAsync(user, password))
        {
            await users.ResetAccessFailedCountAsync(user);
            return PasswordCheckResult.Success;
        }

        await users.AccessFailedAsync(user);
        return await users.IsLockedOutAsync(user) ? PasswordCheckResult.LockedOut : PasswordCheckResult.Failed;
    }

    public async Task<IReadOnlyList<UserAccount>> ListStaffAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var rows = await Accounts()
            .Where(a => a.TenantId == tenantId && (a.Role == Roles.Admin || a.Role == Roles.Agent))
            .OrderBy(a => a.FullName)
            .ToListAsync(cancellationToken);

        return rows.Select(r => r.ToAccount()).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(Guid tenantId, IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await db.Users
            .Where(u => u.TenantId == tenantId && ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);
    }

    /// <summary>Users joined with their single role. Identity tables are not tenant-filtered, so callers filter explicitly.</summary>
    private IQueryable<AccountRow> Accounts() =>
        from u in db.Users.AsNoTracking()
        join ur in db.UserRoles on u.Id equals ur.UserId
        join r in db.Roles on ur.RoleId equals r.Id
        select new AccountRow { Id = u.Id, TenantId = u.TenantId, Email = u.Email!, NormalizedEmail = u.NormalizedEmail!, FullName = u.FullName, Role = r.Name! };

    private static RequestValidationException ToValidationException(IdentityResult result)
    {
        var errors = result.Errors
            .GroupBy(e => e.Code.StartsWith("Password", StringComparison.Ordinal) ? "password"
                : e.Code.Contains("Email", StringComparison.Ordinal) || e.Code.Contains("UserName", StringComparison.Ordinal) ? "email"
                : "general")
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

        return new RequestValidationException(errors);
    }

    /// <summary>Uses init properties (not a constructor) so EF Core can still translate filters applied after the projection.</summary>
    private sealed class AccountRow
    {
        public Guid Id { get; init; }

        public Guid TenantId { get; init; }

        public required string Email { get; init; }

        public required string NormalizedEmail { get; init; }

        public required string FullName { get; init; }

        public required string Role { get; init; }

        public UserAccount ToAccount() => new(Id, TenantId, Email, FullName, Role);
    }
}
