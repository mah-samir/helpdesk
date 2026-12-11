using System.Reflection;
using FluentValidation;
using Helpdesk.Application.Abstractions.Events;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Behaviors;
using Helpdesk.Application.Common;
using Helpdesk.Application.Features.Auth;
using Helpdesk.Application.Features.Tickets;
using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddScoped<ISender, Sender>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        RegisterClosedImplementations(services, assembly, typeof(IRequestHandler<,>));
        RegisterClosedImplementations(services, assembly, typeof(IDomainEventHandler<>));

        // Order matters: logging wraps everything, validation runs before the handler,
        // and the cache is only cleared after the handler succeeded.
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(DashboardCacheBehavior<,>));

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        ValidatorOptions.Global.DisplayNameResolver = (_, member, _) => member is null ? null : Text.Find($"field.{member.Name}");

        services.AddScoped<AuthSessionIssuer>();
        services.AddScoped<TicketReader>();
        services.AddHybridCache();

        return services;
    }

    /// <summary>Registers every concrete class that implements a closed version of <paramref name="openInterface"/>.</summary>
    private static void RegisterClosedImplementations(IServiceCollection services, Assembly assembly, Type openInterface)
    {
        var registrations =
            from type in assembly.GetTypes()
            where type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
            from @interface in type.GetInterfaces()
            where @interface.IsGenericType && @interface.GetGenericTypeDefinition() == openInterface
            select (@interface, type);

        foreach (var (@interface, type) in registrations)
        {
            services.AddScoped(@interface, type);
        }
    }
}
