namespace Helpdesk.Application.Abstractions.Auth;

/// <summary>A user as the application sees it, without ASP.NET Core Identity's types leaking in.</summary>
public sealed record UserAccount(Guid Id, Guid TenantId, string Email, string FullName, string Role);

/// <summary>Wraps ASP.NET Core Identity so handlers don't depend on it directly.</summary>
public interface IIdentityService
{
    /// <summary>Creates a user with one role. Throws a validation error if Identity rejects the data.</summary>
    Task<UserAccount> CreateUserAsync(Guid tenantId, string email, string fullName, string password, string role, CancellationToken cancellationToken);

    Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Checks a password and counts failures towards lockout.</summary>
    Task<PasswordCheckResult> CheckPasswordAsync(Guid userId, string password);

    Task<IReadOnlyList<UserAccount>> ListStaffAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>Display names for a set of users in one company. Unknown ids are left out.</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(Guid tenantId, IEnumerable<Guid> userIds, CancellationToken cancellationToken);
}

public enum PasswordCheckResult
{
    Success,
    Failed,
    LockedOut,
}
