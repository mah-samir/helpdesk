import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  Category,
  Dashboard,
  Invitation,
  Paged,
  Portal,
  QueueFilter,
  SlaPolicy,
  TeamMember,
  TicketDetails,
  TicketMessage,
  TicketPriority,
  TicketStatus,
  TicketSummary,
} from './models';

export interface NewTicket {
  subject: string;
  description: string;
  priority: TicketPriority;
  categoryId: string | null;
  tags: string[];
}

/** Every call the app makes to the API (except sign-in, which lives in AuthService). */
@Injectable({ providedIn: 'root' })
export class HelpdeskApi {
  private readonly http = inject(HttpClient);

  queue(filter: QueueFilter) {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filter)) {
      if (value !== null && value !== undefined && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return this.http.get<Paged<TicketSummary>>('/api/tickets', { params });
  }

  myTickets(page: number, pageSize: number) {
    return this.http.get<Paged<TicketSummary>>('/api/tickets/mine', { params: { page, pageSize } });
  }

  ticket(id: string) {
    return this.http.get<TicketDetails>(`/api/tickets/${id}`);
  }

  createTicket(ticket: NewTicket) {
    return this.http.post<TicketSummary>('/api/tickets', ticket);
  }

  addMessage(ticketId: string, body: string, isInternal: boolean) {
    return this.http.post<TicketMessage>(`/api/tickets/${ticketId}/messages`, { body, isInternal });
  }

  changeStatus(ticketId: string, status: TicketStatus) {
    return this.http.put<TicketSummary>(`/api/tickets/${ticketId}/status`, { status });
  }

  changePriority(ticketId: string, priority: TicketPriority) {
    return this.http.put<TicketSummary>(`/api/tickets/${ticketId}/priority`, { priority });
  }

  assign(ticketId: string, assigneeId: string | null) {
    return this.http.put<TicketSummary>(`/api/tickets/${ticketId}/assignee`, { assigneeId });
  }

  categories() {
    return this.http.get<Category[]>('/api/categories');
  }

  createCategory(name: string) {
    return this.http.post<Category>('/api/categories', { name });
  }

  team() {
    return this.http.get<TeamMember[]>('/api/team');
  }

  invitations() {
    return this.http.get<Invitation[]>('/api/team/invitations');
  }

  invite(email: string) {
    return this.http.post<Invitation>('/api/team/invitations', { email });
  }

  slaPolicies() {
    return this.http.get<SlaPolicy[]>('/api/sla/policies');
  }

  updateSlaPolicies(policies: SlaPolicy[]) {
    return this.http.put<SlaPolicy[]>('/api/sla/policies', { policies });
  }

  dashboard() {
    return this.http.get<Dashboard>('/api/dashboard');
  }

  portal(slug: string) {
    return this.http.get<Portal>(`/api/portal/${slug}`);
  }
}
