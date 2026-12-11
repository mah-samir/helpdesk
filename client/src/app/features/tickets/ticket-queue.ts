import { ChangeDetectionStrategy, Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from 'primeng/button';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { Select } from 'primeng/select';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { debounceTime, distinctUntilChanged, throttleTime } from 'rxjs';
import { HelpdeskApi } from '../../core/api/helpdesk-api';
import {
  QueueFilter,
  SLA_STATES,
  SlaState,
  TICKET_PRIORITIES,
  TICKET_STATUSES,
  TicketPriority,
  TicketStatus,
} from '../../core/api/models';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { RelativeTimePipe } from '../../shared/relative-time.pipe';
import { PriorityTag, SlaBadge, StatusTag } from '../../shared/ticket-badges';

type SortField = NonNullable<QueueFilter['sort']>;

/** The agent's work list: every open ticket in the company, with filters, sorting and paging. */
@Component({
  selector: 'hd-ticket-queue',
  imports: [
    FormsModule,
    RouterLink,
    TranslocoPipe,
    Button,
    IconField,
    InputIcon,
    InputText,
    Select,
    TableModule,
    StatusTag,
    PriorityTag,
    SlaBadge,
    RelativeTimePipe,
  ],
  templateUrl: './ticket-queue.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TicketQueuePage {
  private readonly api = inject(HelpdeskApi);
  private readonly router = inject(Router);

  protected readonly statuses = TICKET_STATUSES;
  protected readonly priorities = TICKET_PRIORITIES;
  protected readonly slaStates = SLA_STATES;
  protected readonly assigneeOptions = ['me', 'unassigned'];
  protected readonly pageSize = 20;

  protected readonly status = signal<TicketStatus | null>(null);
  protected readonly priority = signal<TicketPriority | null>(null);
  protected readonly sla = signal<SlaState | null>(null);
  protected readonly assignee = signal<string | null>(null);
  protected readonly categoryId = signal<string | null>(null);
  protected readonly searchText = signal('');
  protected readonly sort = signal<SortField>('UpdatedAt');
  protected readonly descending = signal(true);

  /** Typing waits a moment before searching, so we don't call the API on every key press. */
  private readonly search = toSignal(toObservable(this.searchText).pipe(debounceTime(300), distinctUntilChanged()), {
    initialValue: '',
  });

  /** Back to the first page whenever a filter changes. */
  protected readonly page = linkedSignal({
    source: () => [this.status(), this.priority(), this.sla(), this.assignee(), this.categoryId(), this.search()],
    computation: () => 1,
  });

  private readonly filter = computed<QueueFilter>(() => ({
    status: this.status(),
    priority: this.priority(),
    sla: this.sla(),
    assignee: this.assignee(),
    categoryId: this.categoryId(),
    search: this.search(),
    sort: this.sort(),
    descending: this.descending(),
    page: this.page(),
    pageSize: this.pageSize,
  }));

  protected readonly tickets = rxResource({ params: () => this.filter(), stream: ({ params }) => this.api.queue(params) });
  protected readonly categories = rxResource({ stream: () => this.api.categories() });
  protected readonly hasFilters = computed(
    () => !!(this.status() || this.priority() || this.sla() || this.assignee() || this.categoryId() || this.search()),
  );

  constructor() {
    // Someone created or changed a ticket: reload, but at most every two seconds when it's busy.
    inject(RealtimeService)
      .ticketChanged$.pipe(throttleTime(2000, undefined, { leading: true, trailing: true }), takeUntilDestroyed())
      .subscribe(() => this.tickets.reload());
  }

  protected onLazyLoad(event: TableLazyLoadEvent) {
    if (event.sortField) {
      this.sort.set(event.sortField as SortField);
      this.descending.set(event.sortOrder === -1);
    }
    this.page.set(Math.floor((event.first ?? 0) / this.pageSize) + 1);
  }

  protected clearFilters() {
    this.status.set(null);
    this.priority.set(null);
    this.sla.set(null);
    this.assignee.set(null);
    this.categoryId.set(null);
    this.searchText.set('');
  }

  protected open(id: string) {
    void this.router.navigate(['/tickets', id]);
  }
}
