using FluentValidation;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Domain.Tickets;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Sla;

public sealed record SlaPolicyDto(TicketPriority Priority, int FirstResponseMinutes, int ResolutionMinutes);

public sealed record GetSlaPoliciesQuery : IRequest<IReadOnlyList<SlaPolicyDto>>;

internal sealed class GetSlaPoliciesHandler(IApplicationDbContext db) : IRequestHandler<GetSlaPoliciesQuery, IReadOnlyList<SlaPolicyDto>>
{
    public async Task<IReadOnlyList<SlaPolicyDto>> Handle(GetSlaPoliciesQuery request, CancellationToken cancellationToken) =>
        await db.SlaPolicies
            .OrderByDescending(p => p.Priority)
            .Select(p => new SlaPolicyDto(p.Priority, p.FirstResponseMinutes, p.ResolutionMinutes))
            .ToListAsync(cancellationToken);
}

/// <summary>Updates the targets. New targets apply to tickets opened or re-prioritised after the change.</summary>
public sealed record UpdateSlaPoliciesCommand(IReadOnlyList<SlaPolicyDto> Policies) : IRequest<IReadOnlyList<SlaPolicyDto>>;

internal sealed class UpdateSlaPoliciesValidator : AbstractValidator<UpdateSlaPoliciesCommand>
{
    public UpdateSlaPoliciesValidator()
    {
        RuleFor(x => x.Policies).NotEmpty()
            .Must(p => p.Select(x => x.Priority).Distinct().Count() == p.Count)
            .WithMessage("Each priority can only appear once.");

        RuleForEach(x => x.Policies).ChildRules(policy =>
        {
            policy.RuleFor(p => p.Priority).IsInEnum();
            policy.RuleFor(p => p.FirstResponseMinutes).InclusiveBetween(1, 60 * 24 * 30);
            policy.RuleFor(p => p.ResolutionMinutes).InclusiveBetween(1, 60 * 24 * 90)
                .GreaterThanOrEqualTo(p => p.FirstResponseMinutes);
        });
    }
}

internal sealed class UpdateSlaPoliciesHandler(IApplicationDbContext db, ISender sender)
    : IRequestHandler<UpdateSlaPoliciesCommand, IReadOnlyList<SlaPolicyDto>>
{
    public async Task<IReadOnlyList<SlaPolicyDto>> Handle(UpdateSlaPoliciesCommand request, CancellationToken cancellationToken)
    {
        var existing = await db.SlaPolicies.ToDictionaryAsync(p => p.Priority, cancellationToken);

        foreach (var update in request.Policies)
        {
            existing[update.Priority].Update(update.FirstResponseMinutes, update.ResolutionMinutes);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await sender.Send(new GetSlaPoliciesQuery(), cancellationToken);
    }
}
