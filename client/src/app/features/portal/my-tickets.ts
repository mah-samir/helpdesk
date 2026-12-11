import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { TranslocoPipe } from '@jsverse/transloco';
import { HelpdeskApi } from '../../core/api/helpdesk-api';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { RelativeTimePipe } from '../../shared/relative-time.pipe';
import { StatusTag } from '../../shared/ticket-badges';

/** A customer's own tickets, newest activity first. */
@Component({
  selector: 'hd-my-tickets',
  imports: [
    RouterLink,
    TranslocoPipe,
    MatButton,
    MatIcon,
    MatPaginator,
    StatusTag,
    RelativeTimePipe,
  ],
  template: `
    <div class="flex items-center justify-between mb-4">
      <h1 class="text-2xl font-semibold">{{ 'nav.myTickets' | transloco }}</h1>
      <a matButton="filled" routerLink="/tickets/new"
        ><mat-icon>add</mat-icon>{{ 'nav.newTicket' | transloco }}</a
      >
    </div>

    <div class="card !p-0 overflow-hidden">
      @if (tickets.isLoading() && !tickets.hasValue()) {
        @for (i of [1, 2, 3]; track i) {
          <div class="p-4 border-b border-surface-100 dark:border-surface-800">
            <div class="skeleton h-10"></div>
          </div>
        }
      } @else if (tickets.value()?.items?.length === 0) {
        <div class="p-10 text-center text-surface-500">
          <mat-icon class="!size-10 !text-4xl mb-3" aria-hidden="true">inbox</mat-icon>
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
              <span class="block text-sm text-surface-500"
                >{{ 'tickets.updated' | transloco }} {{ ticket.updatedAt | relativeTime }}</span
              >
            </span>
            <hd-status-tag [status]="ticket.status" />
          </a>
        }
      }
    </div>

    @if ((tickets.value()?.totalCount ?? 0) > pageSize) {
      <mat-paginator
        class="mt-4 rounded-xl"
        [length]="tickets.value()!.totalCount"
        [pageSize]="pageSize"
        [pageIndex]="page() - 1"
        [hidePageSize]="true"
        (page)="onPage($event)"
      />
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

  protected onPage(event: PageEvent) {
    this.page.set(event.pageIndex + 1);
  }
}
