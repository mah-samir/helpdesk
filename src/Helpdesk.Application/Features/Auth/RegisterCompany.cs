using FluentValidation;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Exceptions;
using Helpdesk.Domain.Categories;
using Helpdesk.Domain.Sla;
using Helpdesk.Domain.Tenants;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Auth;

/// <summary>Signs a new company up and makes the person signing up its first admin.</summary>
public sealed record RegisterCompanyCommand(
    string CompanyName,
    string Slug,
    string FullName,
    string Email,
    string Password) : IRequest<AuthResult>;

internal sealed class RegisterCompanyValidator : AbstractValidator<RegisterCompanyCommand>
{
    public RegisterCompanyValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Slug).NotEmpty().Length(3, 40).Matches("^[a-z0-9]+(-[a-z0-9]+)*$");
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).Password();
    }
}

internal sealed class RegisterCompanyHandler(
    IApplicationDbContext db,
    IIdentityService identity,
    AuthSessionIssuer sessions,
    TimeProvider clock) : IRequestHandler<RegisterCompanyCommand, AuthResult>
{
    private static readonly string[] DefaultCategories = ["General", "Billing", "Technical"];

    public async Task<AuthResult> Handle(RegisterCompanyCommand request, CancellationToken cancellationToken)
    {
        if (await db.Tenants.AnyAsync(t => t.Slug == request.Slug, cancellationToken))
        {
            throw new ConflictException("tenant.slug_taken", "That portal address is already taken.");
        }

        if (await identity.FindByEmailAsync(request.Email, cancellationToken) is not null)
        {
            throw new ConflictException("auth.email_taken", "An account with this email already exists.");
        }

        // The company, its defaults and its admin are created together or not at all.
        var admin = await db.InTransactionAsync(async ct =>
        {
            var tenant = Tenant.Create(request.CompanyName, request.Slug, clock.GetUtcNow());
            db.Tenants.Add(tenant);
            db.SlaPolicies.AddRange(SlaPolicy.DefaultsFor(tenant.Id));
            db.Categories.AddRange(DefaultCategories.Select(name => Category.Create(tenant.Id, name)));
            await db.SaveChangesAsync(ct);

            return await identity.CreateUserAsync(tenant.Id, request.Email, request.FullName, request.Password, Roles.Admin, ct);
        }, cancellationToken);

        return await sessions.IssueAsync(admin, familyId: null, cancellationToken);
    }
}
