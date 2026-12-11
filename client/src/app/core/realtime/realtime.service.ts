import { Injectable, effect, inject, signal } from '@angular/core';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { TicketMessage, TicketSummary, UserNotification } from '../api/models';
import { AuthService } from '../auth/auth.service';

/**
 * One SignalR connection for the signed-in user. Pages subscribe to the streams they care about;
 * the ticket page also joins that ticket's group so it gets new messages as they're posted.
 */
@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly auth = inject(AuthService);
  private connection: HubConnection | null = null;
  private readonly joinedTickets = new Set<string>();

  readonly connected = signal(false);
  readonly ticketChanged$ = new Subject<TicketSummary>();
  readonly messageAdded$ = new Subject<{ ticketId: string; message: TicketMessage }>();
  readonly notification$ = new Subject<UserNotification>();

  constructor() {
    effect(() => {
      if (this.auth.isSignedIn()) {
        void this.start();
      } else {
        void this.stop();
      }
    });
  }

  async joinTicket(ticketId: string) {
    this.joinedTickets.add(ticketId);
    if (this.connection?.state === HubConnectionState.Connected) {
      await this.connection.invoke('JoinTicket', ticketId).catch(() => undefined);
    }
  }

  async leaveTicket(ticketId: string) {
    this.joinedTickets.delete(ticketId);
    if (this.connection?.state === HubConnectionState.Connected) {
      await this.connection.invoke('LeaveTicket', ticketId).catch(() => undefined);
    }
  }

  private async start() {
    if (this.connection) return;

    const connection = new HubConnectionBuilder()
      .withUrl('/hubs/helpdesk', { accessTokenFactory: () => this.auth.accessToken() ?? '' })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('TicketChanged', (ticket: TicketSummary) => this.ticketChanged$.next(ticket));
    connection.on('MessageAdded', (ticketId: string, message: TicketMessage) =>
      this.messageAdded$.next({ ticketId, message }),
    );
    connection.on('Notification', (notification: UserNotification) =>
      this.notification$.next(notification),
    );
    connection.onreconnecting(() => this.connected.set(false));
    connection.onreconnected(() => {
      this.connected.set(true);
      // Groups don't survive a reconnect, so rejoin the tickets that are open.
      this.joinedTickets.forEach(
        (id) => void connection.invoke('JoinTicket', id).catch(() => undefined),
      );
    });
    connection.onclose(() => this.connected.set(false));

    this.connection = connection;
    try {
      await connection.start();
      this.connected.set(true);
      this.joinedTickets.forEach(
        (id) => void connection.invoke('JoinTicket', id).catch(() => undefined),
      );
    } catch {
      this.connected.set(false);
    }
  }

  private async stop() {
    const connection = this.connection;
    this.connection = null;
    this.joinedTickets.clear();
    this.connected.set(false);
    await connection?.stop();
  }
}
