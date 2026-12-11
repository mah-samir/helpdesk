import { DecimalPipe, PercentPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Skeleton } from 'primeng/skeleton';
import { throttleTime } from 'rxjs';
import { HelpdeskApi } from '../../core/api/helpdesk-api';
import { TicketStatus } from '../../core/api/models';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { RelativeTimePipe } from '../../shared/relative-time.pipe';

const STATUS_COLORS: Record<TicketStatus, string> = {
  New: 'bg-sky-500',
  Open: 'bg-amber-500',
  Pending: 'bg-slate-400',
  Resolved: 'bg-emerald-500',
  Closed: 'bg-slate-700 dark:bg-slate-300',
};

/** Numbers a support lead checks each morning. The API caches them for a minute. */
@Component({
  selector: 'hd-dashboard',
  imports: [RouterLink, TranslocoPipe, Skeleton, DecimalPipe, PercentPipe, RelativeTimePipe],
  templateUrl: './dashboard.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DashboardPage {
  private readonly api = inject(HelpdeskApi);
  protected readonly data = rxResource({ stream: () => this.api.dashboard() });
  protected readonly colors = STATUS_COLORS;

  protected readonly totalTickets = computed(() =>
    (this.data.value()?.byStatus ?? []).reduce((sum, s) => sum + s.count, 0),
  );
  protected readonly busiestAgent = computed(() =>
    Math.max(1, ...(this.data.value()?.ticketsPerAgent ?? []).map((a) => a.openTickets)),
  );

  constructor() {
    inject(RealtimeService)
      .ticketChanged$.pipe(throttleTime(5000, undefined, { leading: false, trailing: true }), takeUntilDestroyed())
      .subscribe(() => this.data.reload());
  }

  /** Width of a bar as a share of the whole, for the simple CSS bar charts. */
  protected share(value: number, total: number): string {
    return total === 0 ? '0%' : `${Math.round((value / total) * 100)}%`;
  }
}
