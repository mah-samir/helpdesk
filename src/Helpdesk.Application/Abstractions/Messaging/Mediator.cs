namespace Helpdesk.Application.Abstractions.Messaging;

/// <summary>A command or query that produces <typeparamref name="TResponse"/>.</summary>
public interface IRequest<out TResponse>;

/// <summary>Handles exactly one request type.</summary>
public interface IRequestHandler<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}

public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();

/// <summary>
/// Code that wraps every request, such as validation or logging. Behaviors run in the order they
/// were registered, and each one decides whether to call <c>next</c>.
/// </summary>
public interface IPipelineBehavior<in TRequest, TResponse>
    where TRequest : notnull
{
    Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken);
}

/// <summary>Sends a request through the pipeline to its handler.</summary>
public interface ISender
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}

/// <summary>Return type for commands that have nothing to return.</summary>
public readonly record struct Unit
{
    public static readonly Unit Value = default;
}
