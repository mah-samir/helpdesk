// Shapes of the API's JSON. Kept by hand in one file so they're easy to compare with the C# records.

export type Role = 'Admin' | 'Agent' | 'Customer';
export type TicketStatus = 'New' | 'Open' | 'Pending' | 'Resolved' | 'Closed';
export type TicketPriority = 'Low' | 'Normal' | 'High' | 'Urgent';
export type SlaState = 'OnTrack' | 'AtRisk' | 'Breached' | 'Stopped';
export type TicketEventType =
  | 'Created'
  | 'StatusChanged'
  | 'Assigned'
  | 'PriorityChanged'
  | 'Replied'
  | 'NoteAdded'
  | 'SlaStateChanged';

export const TICKET_STATUSES: TicketStatus[] = ['New', 'Open', 'Pending', 'Resolved', 'Closed'];
export const TICKET_PRIORITIES: TicketPriority[] = ['Urgent', 'High', 'Normal', 'Low'];
export const SLA_STATES: SlaState[] = ['OnTrack', 'AtRisk', 'Breached'];

export interface CurrentUser {
  id: string;
  email: string;
  fullName: string;
  role: Role;
  tenantId: string;
  tenantName: string;
  tenantSlug: string;
}

export interface Session {
  accessToken: string;
  accessTokenExpiresAt: string;
  user: CurrentUser;
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface TicketSummary {
  id: string;
  number: number;
  subject: string;
  status: TicketStatus;
  priority: TicketPriority;
  slaState: SlaState;
  categoryId: string | null;
  categoryName: string | null;
  tags: string[];
  requesterId: string;
  requesterName: string;
  assigneeId: string | null;
  assigneeName: string | null;
  createdAt: string;
  updatedAt: string;
  dueAt: string | null;
}

export interface TicketMessage {
  id: string;
  authorId: string;
  authorName: string;
  authorIsStaff: boolean;
  body: string;
  isInternal: boolean;
  createdAt: string;
}

export interface TicketEvent {
  id: string;
  type: TicketEventType;
  actorName: string | null;
  fromValue: string | null;
  toValue: string | null;
  occurredAt: string;
}

export interface TicketDetails {
  summary: TicketSummary;
  description: string;
  firstResponseDueAt: string;
  resolutionDueAt: string;
  firstRespondedAt: string | null;
  resolvedAt: string | null;
  closedAt: string | null;
  nextStatuses: TicketStatus[];
  messages: TicketMessage[];
  history: TicketEvent[];
}

export interface Category {
  id: string;
  name: string;
}

export interface TeamMember {
  id: string;
  fullName: string;
  email: string;
  role: Role;
}

export interface Invitation {
  id: string;
  email: string;
  createdAt: string;
  expiresAt: string;
  accepted: boolean;
}

export interface SlaPolicy {
  priority: TicketPriority;
  firstResponseMinutes: number;
  resolutionMinutes: number;
}

export interface Dashboard {
  byStatus: { status: TicketStatus; count: number }[];
  openTickets: number;
  atRisk: number;
  breached: number;
  breachRate: number;
  averageFirstResponseMinutes: number | null;
  ticketsPerAgent: { agentId: string; name: string; openTickets: number }[];
  generatedAt: string;
}

export interface Portal {
  name: string;
  slug: string;
}

export interface UserNotification {
  type: 'assigned' | 'sla_at_risk' | 'sla_breached';
  ticketId: string;
  ticketNumber: number;
  subject: string;
}

/** Error body the API returns (RFC 9457 problem details plus a stable code). */
export interface ApiProblem {
  status: number;
  title: string;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
}

export interface QueueFilter {
  status?: TicketStatus | null;
  priority?: TicketPriority | null;
  sla?: SlaState | null;
  categoryId?: string | null;
  assignee?: string | null;
  search?: string | null;
  sort?: 'UpdatedAt' | 'CreatedAt' | 'Priority' | 'DueAt' | 'Number';
  descending?: boolean;
  page?: number;
  pageSize?: number;
}
