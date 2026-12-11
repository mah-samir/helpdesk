import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { MatIcon } from '@angular/material/icon';
import { SlaState, TicketPriority, TicketStatus } from '../core/api/models';
import { RelativeTimePipe } from './relative-time.pipe';

const STATUS_COLORS: Record<TicketStatus, string> = {
  New: 'bg-sky-100 text-sky-800 dark:bg-sky-950 dark:text-sky-200',
  Open: 'bg-amber-100 text-amber-800 dark:bg-amber-950 dark:text-amber-200',
  Pending: 'bg-surface-200 text-surface-700 dark:bg-surface-800 dark:text-surface-200',
  Resolved: 'bg-emerald-100 text-emerald-800 dark:bg-emerald-950 dark:text-emerald-200',
  Closed: 'bg-surface-700 text-surface-0 dark:bg-surface-200 dark:text-surface-900',
};

const PRIORITY_COLORS: Record<TicketPriority, string> = {
  Urgent: 'bg-red-100 text-red-800 dark:bg-red-950 dark:text-red-200',
  High: 'bg-orange-100 text-orange-800 dark:bg-orange-950 dark:text-orange-200',
  Normal: 'bg-sky-100 text-sky-800 dark:bg-sky-950 dark:text-sky-200',
  Low: 'bg-surface-200 text-surface-700 dark:bg-surface-800 dark:text-surface-200',
};

@Component({
  selector: 'hd-status-tag',
  imports: [TranslocoPipe],
  template: `<span class="badge" [class]="color()">{{ 'status.' + status() | transloco }}</span>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusTag {
  readonly status = input.required<TicketStatus>();
  protected readonly color = computed(() => STATUS_COLORS[this.status()]);
}

@Component({
  selector: 'hd-priority-tag',
  imports: [TranslocoPipe],
  template: `<span class="badge rounded-full" [class]="color()">{{
    'priority.' + priority() | transloco
  }}</span>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PriorityTag {
  readonly priority = input.required<TicketPriority>();
  protected readonly color = computed(() => PRIORITY_COLORS[this.priority()]);
}

/** Shows where a ticket stands against its deadline, e.g. a red "Breached" or "due in 20 minutes". */
@Component({
  selector: 'hd-sla-badge',
  imports: [TranslocoPipe, RelativeTimePipe, MatIcon],
  template: `
    @if (state() !== 'Stopped') {
      <span class="inline-flex items-center gap-1.5 text-sm whitespace-nowrap" [class]="color()">
        <mat-icon class="!size-[18px] !text-[18px]">{{ icon() }}</mat-icon>
        @if (state() === 'Breached') {
          {{ 'sla.Breached' | transloco }}
        } @else if (dueAt()) {
          {{ 'sla.due' | transloco }} {{ dueAt()! | relativeTime }}
        }
      </span>
    } @else {
      <span class="text-sm text-surface-400">—</span>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SlaBadge {
  readonly state = input.required<SlaState>();
  readonly dueAt = input<string | null>(null);

  protected readonly color = computed(() => {
    switch (this.state()) {
      case 'Breached':
        return 'text-red-600 dark:text-red-400 font-medium';
      case 'AtRisk':
        return 'text-amber-600 dark:text-amber-400 font-medium';
      default:
        return 'text-surface-600 dark:text-surface-300';
    }
  });

  protected readonly icon = computed(() =>
    this.state() === 'Breached' ? 'error' : this.state() === 'AtRisk' ? 'schedule' : 'check_circle',
  );
}
