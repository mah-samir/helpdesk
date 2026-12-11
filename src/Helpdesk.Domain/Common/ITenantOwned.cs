namespace Helpdesk.Domain.Common;

/// <summary>
/// Marks data that belongs to one company. The persistence layer filters every query on
/// <see cref="TenantId"/> and refuses to save rows for another tenant.
/// </summary>
public interface ITenantOwned
{
    Guid TenantId { get; }
}
