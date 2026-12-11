import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CdkTextareaAutosize } from '@angular/cdk/text-field';
import { FormsModule } from '@angular/forms';
import { MatButton } from '@angular/material/button';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { MatOption, MatSelect } from '@angular/material/select';
import { MatSlideToggle } from '@angular/material/slide-toggle';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { Observable, filter, of } from 'rxjs';
import { HelpdeskApi } from '../../core/api/helpdesk-api';
import {
  TICKET_PRIORITIES,
  TicketEvent,
  TicketPriority,
  TicketStatus,
} from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { AuthService } from '../../core/auth/auth.service';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { Notifier } from '../../core/ui/notifier';
import { RelativeTimePipe } from '../../shared/relative-time.pipe';
import { PriorityTag, SlaBadge, StatusTag } from '../../shared/ticket-badges';

@Component({
  selector: 'hd-ticket-detail',
  imports: [
    FormsModule,
    RouterLink,
    TranslocoPipe,
    CdkTextareaAutosize,
    MatButton,
    MatFormField,
    MatLabel,
    MatIcon,
    MatInput,
    MatProgressSpinner,
    MatSelect,
    MatOption,
    MatSlideToggle,
    StatusTag,
    PriorityTag,
    SlaBadge,
    RelativeTimePipe,
  ],
  templateUrl: './ticket-detail.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TicketDetailPage {
  private readonly api = inject(HelpdeskApi);
  private readonly realtime = inject(RealtimeService);
  private readonly notifier = inject(Notifier);
  private readonly transloco = inject(TranslocoService);
  protected readonly auth = inject(AuthService);

  /** Route parameter, bound by withComponentInputBinding(). */
  readonly id = input.required<string>();

  protected readonly ticket = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.api.ticket(params),
  });
  protected readonly team = rxResource({
    params: () => this.auth.isStaff(),
    stream: ({ params: isStaff }) => (isStaff ? this.api.team() : of([])),
  });

  protected readonly priorities = TICKET_PRIORITIES;
  protected readonly replyBody = signal('');
  protected readonly internal = signal(false);
  protected readonly sending = signal(false);
  protected readonly saving = signal(false);

  protected readonly summary = computed(() => this.ticket.value()?.summary);
  protected readonly isClosed = computed(() => this.summary()?.status === 'Closed');
  protected readonly staffMembers = computed(() =>
    (this.team.value() ?? []).filter((member) => member.role !== 'Customer'),
  );
  protected readonly backLink = computed(() => (this.auth.isStaff() ? '/tickets' : '/my-tickets'));

  constructor() {
    const destroyRef = inject(DestroyRef);

    // Join the ticket's live group while the page is open, and leave when it changes or closes.
    effect((onCleanup) => {
      const id = this.id();
      void this.realtime.joinTicket(id);
      onCleanup(() => void this.realtime.leaveTicket(id));
    });

    this.realtime.messageAdded$
      .pipe(
        filter((e) => e.ticketId === this.id()),
        takeUntilDestroyed(destroyRef),
      )
      .subscribe(({ message }) => {
        this.ticket.update((details) =>
          details && !details.messages.some((m) => m.id === message.id)
            ? { ...details, messages: [...details.messages, message] }
            : details,
        );
      });

    // Status, assignee or deadline changed (by someone else or the SLA job): reload the details.
    this.realtime.ticketChanged$
      .pipe(
        filter((t) => t.id === this.id()),
        takeUntilDestroyed(destroyRef),
      )
      .subscribe(() => this.ticket.reload());
  }

  protected send() {
    const body = this.replyBody().trim();
    if (!body) return;
    this.sending.set(true);
    this.api.addMessage(this.id(), body, this.internal()).subscribe({
      next: (message) => {
        this.replyBody.set('');
        this.sending.set(false);
        this.ticket.update((details) =>
          details && !details.messages.some((m) => m.id === message.id)
            ? { ...details, messages: [...details.messages, message] }
            : details,
        );
        this.ticket.reload(); // status and deadlines may have moved
      },
      error: (error: unknown) => {
        this.sending.set(false);
        this.showError(error);
      },
    });
  }

  protected changeStatus(status: TicketStatus) {
    this.save(this.api.changeStatus(this.id(), status));
  }

  protected changePriority(priority: TicketPriority) {
    this.save(this.api.changePriority(this.id(), priority));
  }

  protected assign(assigneeId: string | null) {
    this.save(this.api.assign(this.id(), assigneeId));
  }

  protected assignToMe() {
    this.assign(this.auth.user()!.id);
  }

  /** One line of the history, e.g. "Sara changed the status from Open to Pending". */
  protected describe(event: TicketEvent): string {
    const t = (key: string, params?: object) => this.transloco.translate(key, params);
    const actor = event.actorName ?? t('history.system');
    const value = (v: string | null, prefix: string) => (v ? t(`${prefix}.${v}`) : '—');

    switch (event.type) {
      case 'StatusChanged':
        return t('history.statusChanged', {
          actor,
          from: value(event.fromValue, 'status'),
          to: value(event.toValue, 'status'),
        });
      case 'PriorityChanged':
        return t('history.priorityChanged', {
          actor,
          from: value(event.fromValue, 'priority'),
          to: value(event.toValue, 'priority'),
        });
      case 'SlaStateChanged':
        return t('history.slaChanged', { to: value(event.toValue, 'sla') });
      case 'Assigned':
        return event.toValue
          ? t('history.assigned', { actor, to: event.toValue })
          : t('history.unassigned', { actor });
      default:
        return t(`history.${event.type}`, { actor });
    }
  }

  private save(request: Observable<unknown>) {
    this.saving.set(true);
    request.subscribe({
      next: () => {
        this.saving.set(false);
        this.ticket.reload();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.showError(error);
        this.ticket.reload();
      },
    });
  }

  private showError(error: unknown) {
    const problem = toProblem(error);
    const text = problem.errors
      ? Object.values(problem.errors)[0]?.[0]
      : (problem.detail ?? problem.title);
    if (text)
      this.notifier.show(
        text.startsWith('errors.') ? this.transloco.translate(text) : text,
        'error',
      );
  }
}
