import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  linkedSignal,
  signal,
} from '@angular/core';
import { rxResource, takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { MatButton } from '@angular/material/button';
import { MatFormField, MatLabel, MatPrefix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatOption, MatSelect } from '@angular/material/select';
import { MatSort, MatSortHeader, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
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
    MatButton,
    MatFormField,
    MatLabel,
    MatPrefix,
    MatIcon,
    MatInput,
    MatSelect,
    MatOption,
    MatTableModule,
    MatSort,
    MatSortHeader,
    MatPaginator,
    MatProgressBar,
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
  protected readonly columns = [
    'number',
    'subject',
    'priority',
    'status',
    'sla',
    'assignee',
    'updated',
  ];

  protected readonly status = signal<TicketStatus | null>(null);
  protected readonly priority = signal<TicketPriority | null>(null);
  protected readonly sla = signal<SlaState | null>(null);
  protected readonly assignee = signal<string | null>(null);
  protected readonly categoryId = signal<string | null>(null);
  protected readonly searchText = signal('');
  protected readonly sort = signal<SortField>('UpdatedAt');
  protected readonly descending = signal(true);

  /** Typing waits a moment before searching, so we don't call the API on every key press. */
  private readonly search = toSignal(
    toObservable(this.searchText).pipe(debounceTime(300), distinctUntilChanged()),
    {
      initialValue: '',
    },
  );

  /** Back to the first page whenever a filter changes. */
  protected readonly page = linkedSignal({
    source: () => [
      this.status(),
      this.priority(),
      this.sla(),
      this.assignee(),
      this.categoryId(),
      this.search(),
    ],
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

  protected readonly tickets = rxResource({
    params: () => this.filter(),
    stream: ({ params }) => this.api.queue(params),
  });
  protected readonly categories = rxResource({ stream: () => this.api.categories() });
  protected readonly hasFilters = computed(
    () =>
      !!(
        this.status() ||
        this.priority() ||
        this.sla() ||
        this.assignee() ||
        this.categoryId() ||
        this.search()
      ),
  );

  constructor() {
    // Someone created or changed a ticket: reload, but at most every two seconds when it's busy.
    inject(RealtimeService)
      .ticketChanged$.pipe(
        throttleTime(2000, undefined, { leading: true, trailing: true }),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.tickets.reload());
  }

  /** Sorting happens on the server, so a new sort just changes the request (and goes back to page one). */
  protected onSort(event: Sort) {
    const fallback = !event.direction;
    this.sort.set(fallback ? 'UpdatedAt' : (event.active as SortField));
    this.descending.set(fallback || event.direction === 'desc');
    this.page.set(1);
  }

  protected onPage(event: PageEvent) {
    this.page.set(event.pageIndex + 1);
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
