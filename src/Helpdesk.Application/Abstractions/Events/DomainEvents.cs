using System.Collections.Concurrent;
using Helpdesk.Domain.Common;
using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Application.Abstractions.Events;

/// <summary>
/// Reacts to a domain event. Handlers run inside the same save as the change that raised the event,
/// so anything they add to the database is committed together with it.
/// </summary>
public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    Task Handle(TEvent domainEvent, CancellationToken cancellationToken);
}

public interface IDomainEventDispatcher
{
    Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken);
}

internal sealed class DomainEventDispatcher(IServiceProvider serviceProvider) : IDomainEventDispatcher
{
    private static readonly ConcurrentDictionary<Type, Func<object, IDomainEvent, CancellationToken, Task>> Invokers = new();

    public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in domainEvents)
        {
            var eventType = domainEvent.GetType();
            var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(eventType);
            var invoke = Invokers.GetOrAdd(eventType, CreateInvoker);

            foreach (var handler in serviceProvider.GetServices(handlerType))
            {
                await invoke(handler!, domainEvent, cancellationToken);
            }
        }
    }

    private static Func<object, IDomainEvent, CancellationToken, Task> CreateInvoker(Type eventType)
    {
        var method = typeof(DomainEventDispatcher)
            .GetMethod(nameof(Invoke), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .MakeGenericMethod(eventType);

        return method.CreateDelegate<Func<object, IDomainEvent, CancellationToken, Task>>();
    }

    private static Task Invoke<TEvent>(object handler, IDomainEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : IDomainEvent =>
        ((IDomainEventHandler<TEvent>)handler).Handle((TEvent)domainEvent, cancellationToken);
}
