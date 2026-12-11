using Helpdesk.Domain.Common;
using Helpdesk.Domain.Sla;
using Helpdesk.Domain.Tickets.Events;

namespace Helpdesk.Domain.Tickets;

/// <summary>
/// A support request. This is the aggregate root for its messages: every change goes through a method
/// here, which checks the rules and raises a domain event that becomes a line in the ticket's history.
/// </summary>
public sealed class Ticket : Entity, ITenantOwned
{
    /// <summary>Share of the time for a target that can pass before the ticket counts as at risk.</summary>
    public const double AtRiskThreshold = 0.8;

    public const int MaxTags = 5;

    private readonly List<TicketMessage> _messages = [];
    private List<string> _tags = [];

    private Ticket() { } // EF Core

    public Guid TenantId { get; private set; }

    /// <summary>Human-friendly number, unique within the company.</summary>
    public int Number { get; private set; }

    public string Subject { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public TicketPriority Priority { get; private set; }

    public TicketStatus Status { get; private set; }

    public Guid? CategoryId { get; private set; }

    public IReadOnlyList<string> Tags => _tags.AsReadOnly();

    /// <summary>The customer who opened the ticket.</summary>
    public Guid RequesterId { get; private set; }

    public Guid? AssigneeId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? FirstRespondedAt { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }

    public DateTimeOffset? ClosedAt { get; private set; }

    public DateTimeOffset FirstResponseDueAt { get; private set; }

    public DateTimeOffset ResolutionDueAt { get; private set; }

    public SlaState SlaState { get; private set; }

    /// <summary>When the ticket first missed a target. It stays set, so breach rates stay honest.</summary>
    public DateTimeOffset? SlaBreachedAt { get; private set; }

    public IReadOnlyCollection<TicketMessage> Messages => _messages.AsReadOnly();

    public static Ticket Create(
        Guid tenantId,
        int number,
        Guid requesterId,
        string subject,
        string description,
        TicketPriority priority,
        Guid? categoryId,
        IEnumerable<string> tags,
        SlaPolicy policy,
        DateTimeOffset now)
    {
        EnsurePolicyMatches(policy, tenantId, priority);

        var ticket = new Ticket
        {
            TenantId = tenantId,
            Number = number,
            RequesterId = requesterId,
            Subject = subject.Trim(),
            Description = description.Trim(),
            Priority = priority,
            Status = TicketStatus.New,
            CategoryId = categoryId,
            CreatedAt = now,
            UpdatedAt = now,
            FirstResponseDueAt = now + policy.FirstResponseTarget,
            ResolutionDueAt = now + policy.ResolutionTarget,
            SlaState = SlaState.OnTrack,
        };

        ticket.SetTags(tags);
        ticket.Raise(new TicketCreated(tenantId, ticket.Id, requesterId, number, now));
        return ticket;
    }

    public void SetTags(IEnumerable<string> tags)
    {
        var cleaned = tags
            .Select(t => t.Trim().ToLowerInvariant())
            .Where(t => t.Length > 0)
            .Distinct()
            .ToList();

        if (cleaned.Count > MaxTags)
        {
            throw new DomainException("ticket.too_many_tags", $"A ticket can have at most {MaxTags} tags.");
        }

        _tags = cleaned;
    }

    public void Assign(Guid? agentId, Guid actorId, DateTimeOffset now)
    {
        EnsureNotClosed();

        if (AssigneeId == agentId)
        {
            return;
        }

        var previous = AssigneeId;
        AssigneeId = agentId;
        Touch(now);
        Raise(new TicketAssigned(TenantId, Id, actorId, previous, agentId, now));
    }

    public void ChangeStatus(TicketStatus to, Guid? actorId, DateTimeOffset now)
    {
        if (to == Status)
        {
            return;
        }

        if (!TicketStatusRules.CanMove(Status, to))
        {
            throw new DomainException("ticket.invalid_status_change", $"A ticket cannot move from {Status} to {to}.");
        }

        var from = Status;
        Status = to;

        switch (to)
        {
            case TicketStatus.Resolved:
                ResolvedAt = now;
                SlaState = SlaState.Stopped;
                break;
            case TicketStatus.Closed:
                ClosedAt = now;
                SlaState = SlaState.Stopped;
                break;
            case TicketStatus.Open when from == TicketStatus.Resolved:
                // Reopened: the resolution clock carries on from the original due date.
                ResolvedAt = null;
                SlaState = SlaState.OnTrack;
                EvaluateSla(now);
                break;
        }

        Touch(now);
        Raise(new TicketStatusChanged(TenantId, Id, actorId, from, to, now));
    }

    public void ChangePriority(TicketPriority priority, SlaPolicy policy, Guid actorId, DateTimeOffset now)
    {
        EnsureNotClosed();
        EnsurePolicyMatches(policy, TenantId, priority);

        if (priority == Priority)
        {
            return;
        }

        var from = Priority;
        Priority = priority;

        // Targets are measured from when the ticket was opened, using the new priority's policy.
        FirstResponseDueAt = CreatedAt + policy.FirstResponseTarget;
        ResolutionDueAt = CreatedAt + policy.ResolutionTarget;

        Touch(now);
        Raise(new TicketPriorityChanged(TenantId, Id, actorId, from, priority, now));
        EvaluateSla(now);
    }

    /// <summary>
    /// Adds a public reply or an internal note. An agent's first public reply stops the first-response
    /// clock, and a customer replying to a waiting or resolved ticket puts it back in the agent's queue.
    /// </summary>
    public TicketMessage AddMessage(Guid authorId, bool authorIsAgent, string body, bool isInternal, DateTimeOffset now)
    {
        EnsureNotClosed();

        if (string.IsNullOrWhiteSpace(body))
        {
            throw new DomainException("ticket.message_empty", "Message cannot be empty.");
        }

        if (isInternal && !authorIsAgent)
        {
            throw new DomainException("ticket.notes_agents_only", "Only agents can add internal notes.");
        }

        var message = new TicketMessage(TenantId, Id, authorId, body.Trim(), isInternal, now);
        _messages.Add(message);
        Touch(now);
        Raise(new TicketMessageAdded(TenantId, Id, authorId, message.Id, isInternal, now));

        if (isInternal)
        {
            return message;
        }

        if (authorIsAgent)
        {
            FirstRespondedAt ??= now;

            if (Status == TicketStatus.New)
            {
                ChangeStatus(TicketStatus.Open, authorId, now);
            }

            EvaluateSla(now);
        }
        else if (Status is TicketStatus.Pending or TicketStatus.Resolved)
        {
            ChangeStatus(TicketStatus.Open, authorId, now);
        }

        return message;
    }

    /// <summary>
    /// Works out where the ticket stands against its current target: first response until an agent
    /// has replied, then resolution. Returns true when the state changed.
    /// </summary>
    public bool EvaluateSla(DateTimeOffset now)
    {
        if (Status is TicketStatus.Resolved or TicketStatus.Closed)
        {
            return false;
        }

        var (start, due) = FirstRespondedAt is null
            ? (CreatedAt, FirstResponseDueAt)
            : (CreatedAt, ResolutionDueAt);

        var total = due - start;
        var used = now - start;

        var next = now >= due
            ? SlaState.Breached
            : used.Ticks >= total.Ticks * AtRiskThreshold
                ? SlaState.AtRisk
                : SlaState.OnTrack;

        if (next == SlaState)
        {
            return false;
        }

        var previous = SlaState;
        SlaState = next;

        if (next == SlaState.Breached)
        {
            SlaBreachedAt ??= now;
        }

        Raise(new TicketSlaStateChanged(TenantId, Id, Number, AssigneeId, previous, next, now));
        return true;
    }

    /// <summary>The deadline the ticket is currently working towards, or null when it's resolved or closed.</summary>
    public DateTimeOffset? CurrentDueAt => Status is TicketStatus.Resolved or TicketStatus.Closed
        ? null
        : FirstRespondedAt is null ? FirstResponseDueAt : ResolutionDueAt;

    private void EnsureNotClosed()
    {
        if (Status == TicketStatus.Closed)
        {
            throw new DomainException("ticket.closed", "This ticket is closed and can no longer be changed.");
        }
    }

    private static void EnsurePolicyMatches(SlaPolicy policy, Guid tenantId, TicketPriority priority)
    {
        if (policy.TenantId != tenantId || policy.Priority != priority)
        {
            throw new ArgumentException("SLA policy does not match the ticket's company and priority.", nameof(policy));
        }
    }

    private void Touch(DateTimeOffset now) => UpdatedAt = now;
}
