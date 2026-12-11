using FluentValidation;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Common;
using Helpdesk.Application.Exceptions;

namespace Helpdesk.Application.Features.Auth;

public sealed record LoginCommand(string Email, string Password) : IRequest<AuthResult>;

internal sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

internal sealed class LoginHandler(IIdentityService identity, AuthSessionIssuer sessions)
    : IRequestHandler<LoginCommand, AuthResult>
{
    public async Task<AuthResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await identity.FindByEmailAsync(request.Email, cancellationToken);

        // Same answer for "no such user" and "wrong password", so emails can't be probed.
        var invalid = new UnauthorizedException("auth.invalid_credentials", Text.Get("auth.invalid_credentials", "Email or password is incorrect."));
        if (user is null)
        {
            throw invalid;
        }

        return await identity.CheckPasswordAsync(user.Id, request.Password) switch
        {
            PasswordCheckResult.Success => await sessions.IssueAsync(user, familyId: null, cancellationToken),
            PasswordCheckResult.LockedOut => throw new UnauthorizedException("auth.locked_out", "Too many failed attempts. Try again in a few minutes."),
            _ => throw invalid,
        };
    }
}
