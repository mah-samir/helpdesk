import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from 'primeng/button';
import { Paginator, PaginatorState } from 'primeng/paginator';
import { Skeleton } from 'primeng/skeleton';
import { HelpdeskApi } from '../../core/api/helpdesk-api';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { RelativeTimePipe } from '../../shared/relative-time.pipe';
import { StatusTag } from '../../shared/ticket-badges';

/** A customer's own tickets, newest activity first. */
@Component({
  selector: 'hd-my-tickets',
  imports: [RouterLink, TranslocoPipe, Button, Paginator, Skeleton, StatusTag, RelativeTimePipe],
  template: `
    <div class="flex items-center justify-between mb-4">
      <h1 class="text-2xl font-semibold">{{ 'nav.myTickets' | transloco }}</h1>
      <p-button routerLink="/tickets/new" icon="pi pi-plus" [label]="'nav.newTicket' | transloco" />
    </div>

    <div class="card !p-0 overflow-hidden">
      @if (tickets.isLoading() && !tickets.hasValue()) {
        @for (i of [1, 2, 3]; track i) {
          <div class="p-4 border-b border-surface-100 dark:border-surface-800"><p-skeleton height="2.5rem" /></div>
        }
      } @else if (tickets.value()?.items?.length === 0) {
        <div class="p-10 text-center text-surface-500">
          <i class="pi pi-inbox text-4xl mb-3 block"></i>
          {{ 'tickets.noneYet' | transloco }}
        </div>
      } @else {
        @for (ticket of tickets.value()?.items; track ticket.id) {
          <a
            [routerLink]="['/tickets', ticket.id]"
            class="flex items-center gap-4 p-4 border-b border-surface-100 dark:border-surface-800 hover:bg-surface-50 dark:hover:bg-surface-800/50"
          >
            <span class="text-surface-400 w-12 shrink-0">#{{ ticket.number }}</span>
            <span class="flex-1 min-w-0">
              <span class="block font-medium truncate">{{ ticket.subject }}</span>
              <span class="block text-sm text-surface-500">{{ 'tickets.updated' | transloco }} {{ ticket.updatedAt | relativeTime }}</span>
            </span>
            <hd-status-tag [status]="ticket.status" />
          </a>
        }
      }
    </div>

    @if ((tickets.value()?.totalCount ?? 0) > pageSize) {
      <p-paginator [rows]="pageSize" [totalRecords]="tickets.value()!.totalCount" [first]="(page() - 1) * pageSize" (onPageChange)="onPage($event)" />
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyTicketsPage {
  private readonly api = inject(HelpdeskApi);
  protected readonly pageSize = 20;
  protected readonly page = signal(1);
  protected readonly tickets = rxResource({
    params: () => this.page(),
    stream: ({ params }) => this.api.myTickets(params, this.pageSize),
  });

  constructor() {
    // An agent replied or changed the status: refresh the list so the status is current.
    inject(RealtimeService)
      .ticketChanged$.pipe(takeUntilDestroyed())
      .subscribe(() => this.tickets.reload());
  }

  protected onPage(event: PaginatorState) {
    this.page.set((event.page ?? 0) + 1);
  }
}
