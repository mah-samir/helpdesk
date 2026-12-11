namespace Helpdesk.Domain.Common;

/// <summary>
/// Base class for entities. Ids are version 7 GUIDs, which are time-ordered and index-friendly.
/// Entities can record domain events; the persistence layer dispatches them on save.
/// </summary>
public abstract class Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; protected init; } = Guid.CreateVersion7();

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
