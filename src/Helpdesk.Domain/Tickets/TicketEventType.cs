namespace Helpdesk.Domain.Tickets;

public enum TicketEventType
{
    Created,
    StatusChanged,
    Assigned,
    PriorityChanged,
    Replied,
    NoteAdded,
    SlaStateChanged,
}
