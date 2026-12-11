import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { Tag } from 'primeng/tag';
import { SlaState, TicketPriority, TicketStatus } from '../core/api/models';
import { RelativeTimePipe } from './relative-time.pipe';

type Severity = 'success' | 'info' | 'warn' | 'danger' | 'secondary' | 'contrast';

const STATUS_SEVERITY: Record<TicketStatus, Severity> = {
  New: 'info',
  Open: 'warn',
  Pending: 'secondary',
  Resolved: 'success',
  Closed: 'contrast',
};

const PRIORITY_SEVERITY: Record<TicketPriority, Severity> = {
  Urgent: 'danger',
  High: 'warn',
  Normal: 'info',
  Low: 'secondary',
};

@Component({
  selector: 'hd-status-tag',
  imports: [Tag, TranslocoPipe],
  template: `<p-tag [value]="'status.' + status() | transloco" [severity]="severity()" />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusTag {
  readonly status = input.required<TicketStatus>();
  protected readonly severity = computed(() => STATUS_SEVERITY[this.status()]);
}

@Component({
  selector: 'hd-priority-tag',
  imports: [Tag, TranslocoPipe],
  template: `<p-tag [value]="'priority.' + priority() | transloco" [severity]="severity()" [rounded]="true" />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PriorityTag {
  readonly priority = input.required<TicketPriority>();
  protected readonly severity = computed(() => PRIORITY_SEVERITY[this.priority()]);
}

/** Shows where a ticket stands against its deadline, e.g. a red "Breached" or "due in 20 minutes". */
@Component({
  selector: 'hd-sla-badge',
  imports: [TranslocoPipe, RelativeTimePipe],
  template: `
    @if (state() !== 'Stopped') {
      <span class="inline-flex items-center gap-1.5 text-sm whitespace-nowrap" [class]="color()">
        <i class="pi" [class]="icon()"></i>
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
    this.state() === 'Breached' ? 'pi-exclamation-circle' : this.state() === 'AtRisk' ? 'pi-clock' : 'pi-check-circle',
  );
}
