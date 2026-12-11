using System.Net;
using FluentValidation;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Abstractions.Services;
using Helpdesk.Application.Exceptions;
using Helpdesk.Application.Features.Auth;
using Helpdesk.Domain.Auth;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Team;

public sealed record InvitationDto(Guid Id, string Email, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, bool Accepted);

/// <summary>An admin invites someone to join as an agent. They get an email with a one-time link.</summary>
public sealed record InviteAgentCommand(string Email) : IRequest<InvitationDto>;

internal sealed class InviteAgentValidator : AbstractValidator<InviteAgentCommand>
{
    public InviteAgentValidator() => RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
}

internal sealed class InviteAgentHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IIdentityService identity,
    ITokenService tokens,
    IEmailSender email,
    IAppLinks links,
    TimeProvider clock) : IRequestHandler<InviteAgentCommand, InvitationDto>
{
    public async Task<InvitationDto> Handle(InviteAgentCommand request, CancellationToken cancellationToken)
    {
        if (await identity.FindByEmailAsync(request.Email, cancellationToken) is not null)
        {
            throw new ConflictException("auth.email_taken", "An account with this email already exists.");
        }

        var tenantId = currentUser.RequireTenantId();
        var token = tokens.GenerateOpaqueToken();
        var invitation = Invitation.Create(tenantId, request.Email, tokens.Hash(token), currentUser.RequireUserId(), clock.GetUtcNow());

        db.Invitations.Add(invitation);
        await db.SaveChangesAsync(cancellationToken);

        var company = await db.Tenants.Where(t => t.Id == tenantId).Select(t => t.Name).SingleAsync(cancellationToken);
        var link = links.AcceptInvitation(token);
        await email.SendAsync(
            invitation.Email,
            $"You're invited to join {company} on Helpdesk",
            $"<p>You've been invited to answer tickets for <strong>{WebUtility.HtmlEncode(company)}</strong>.</p>" +
            $"<p><a href=\"{link}\">Accept the invitation</a>. The link works for 7 days.</p>",
            cancellationToken);

        return ToDto(invitation);
    }

    internal static InvitationDto ToDto(Invitation i) => new(i.Id, i.Email, i.CreatedAt, i.ExpiresAt, i.AcceptedAt is not null);
}

public sealed record ListInvitationsQuery : IRequest<IReadOnlyList<InvitationDto>>;

internal sealed class ListInvitationsHandler(IApplicationDbContext db) : IRequestHandler<ListInvitationsQuery, IReadOnlyList<InvitationDto>>
{
    public async Task<IReadOnlyList<InvitationDto>> Handle(ListInvitationsQuery request, CancellationToken cancellationToken) =>
        await db.Invitations
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new InvitationDto(i.Id, i.Email, i.CreatedAt, i.ExpiresAt, i.AcceptedAt != null))
            .ToListAsync(cancellationToken);
}

/// <summary>The invited person picks a name and password. Runs without a signed-in user.</summary>
public sealed record AcceptInvitationCommand(string Token, string FullName, string Password) : IRequest<AuthResult>;

internal sealed class AcceptInvitationValidator : AbstractValidator<AcceptInvitationCommand>
{
    public AcceptInvitationValidator()
    {
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Password).Password();
    }
}

internal sealed class AcceptInvitationHandler(
    IApplicationDbContext db,
    IIdentityService identity,
    ITokenService tokens,
    AuthSessionIssuer sessions,
    TimeProvider clock) : IRequestHandler<AcceptInvitationCommand, AuthResult>
{
    public async Task<AuthResult> Handle(AcceptInvitationCommand request, CancellationToken cancellationToken)
    {
        var hash = tokens.Hash(request.Token);

        // Nobody is signed in yet, so there is no tenant to filter by. The token hash is the lookup key.
        var invitation = await db.Invitations.IgnoreQueryFilters().SingleOrDefaultAsync(i => i.TokenHash == hash, cancellationToken);
        var now = clock.GetUtcNow();

        if (invitation is null || !invitation.CanBeAccepted(now))
        {
            throw new ConflictException("invitation.invalid", "This invitation has expired or was already used.");
        }

        var agent = await db.InTransactionAsync(async ct =>
        {
            invitation.Accept(now);
            await db.SaveChangesAsync(ct);
            return await identity.CreateUserAsync(invitation.TenantId, invitation.Email, request.FullName, request.Password, Roles.Agent, ct);
        }, cancellationToken);

        return await sessions.IssueAsync(agent, familyId: null, cancellationToken);
    }
}

public sealed record TeamMemberDto(Guid Id, string FullName, string Email, string Role);

/// <summary>Agents and admins of the current company, for the assign dropdown and the team page.</summary>
public sealed record ListTeamQuery : IRequest<IReadOnlyList<TeamMemberDto>>;

internal sealed class ListTeamHandler(ICurrentUser currentUser, IIdentityService identity)
    : IRequestHandler<ListTeamQuery, IReadOnlyList<TeamMemberDto>>
{
    public async Task<IReadOnlyList<TeamMemberDto>> Handle(ListTeamQuery request, CancellationToken cancellationToken)
    {
        var staff = await identity.ListStaffAsync(currentUser.RequireTenantId(), cancellationToken);
        return staff.Select(u => new TeamMemberDto(u.Id, u.FullName, u.Email, u.Role)).ToList();
    }
}
