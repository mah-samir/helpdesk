namespace Helpdesk.Domain.Tickets;

/// <summary>How a ticket is doing against its current SLA target.</summary>
public enum SlaState
{
    OnTrack,

    /// <summary>80% or more of the time for the current target has been used.</summary>
    AtRisk,

    /// <summary>The current target's deadline has passed.</summary>
    Breached,

    /// <summary>The ticket is resolved or closed, so no target is running.</summary>
    Stopped,
}
