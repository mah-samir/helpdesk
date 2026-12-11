using FluentValidation;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Auth;

/// <summary>A customer creates an account on one company's support portal.</summary>
public sealed record RegisterCustomerCommand(string TenantSlug, string FullName, string Email, string Password) : IRequest<AuthResult>;

internal sealed class RegisterCustomerValidator : AbstractValidator<RegisterCustomerCommand>
{
    public RegisterCustomerValidator()
    {
        RuleFor(x => x.TenantSlug).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).Password();
    }
}

internal sealed class RegisterCustomerHandler(IApplicationDbContext db, IIdentityService identity, AuthSessionIssuer sessions)
    : IRequestHandler<RegisterCustomerCommand, AuthResult>
{
    public async Task<AuthResult> Handle(RegisterCustomerCommand request, CancellationToken cancellationToken)
    {
        var tenant = await db.Tenants.AsNoTracking().SingleOrDefaultAsync(t => t.Slug == request.TenantSlug, cancellationToken)
            ?? throw new NotFoundException("Portal", request.TenantSlug);

        if (await identity.FindByEmailAsync(request.Email, cancellationToken) is not null)
        {
            throw new ConflictException("auth.email_taken", "An account with this email already exists.");
        }

        var customer = await identity.CreateUserAsync(tenant.Id, request.Email, request.FullName, request.Password, Roles.Customer, cancellationToken);
        return await sessions.IssueAsync(customer, familyId: null, cancellationToken);
    }
}
