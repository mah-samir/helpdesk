using FluentValidation;
using Helpdesk.Application.Behaviors;
using Helpdesk.Application.Exceptions;

namespace Helpdesk.Application.Tests;

public class ValidationBehaviorTests
{
    private sealed record Ping(string Name, int Count);

    private sealed class PingValidator : AbstractValidator<Ping>
    {
        public PingValidator()
        {
            RuleFor(x => x.Name).NotEmpty();
            RuleFor(x => x.Count).GreaterThan(0);
        }
    }

    [Fact]
    public async Task Invalid_request_never_reaches_the_handler()
    {
        var behavior = new ValidationBehavior<Ping, string>([new PingValidator()]);
        var handlerCalled = false;

        var error = await Should.ThrowAsync<RequestValidationException>(() =>
            behavior.Handle(new Ping("", 0), () => { handlerCalled = true; return Task.FromResult("pong"); }, CancellationToken.None));

        handlerCalled.ShouldBeFalse();
        error.Errors.Keys.ShouldBe(["name", "count"], ignoreOrder: true); // camelCase, like the JSON the client sends
    }

    [Fact]
    public async Task Valid_request_is_passed_on()
    {
        var behavior = new ValidationBehavior<Ping, string>([new PingValidator()]);

        var result = await behavior.Handle(new Ping("ok", 1), () => Task.FromResult("pong"), CancellationToken.None);

        result.ShouldBe("pong");
    }
}
