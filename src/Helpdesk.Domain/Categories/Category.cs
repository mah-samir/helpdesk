using Helpdesk.Domain.Common;

namespace Helpdesk.Domain.Categories;

/// <summary>A label an admin defines to group tickets, such as "Billing" or "Bug".</summary>
public sealed class Category : Entity, ITenantOwned
{
    private Category() { } // EF Core

    public Guid TenantId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public static Category Create(Guid tenantId, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("category.name_required", "Category name is required.");
        }

        return new Category { TenantId = tenantId, Name = name.Trim() };
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("category.name_required", "Category name is required.");
        }

        Name = name.Trim();
    }
}
