import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { HelpdeskApi } from '../../core/api/helpdesk-api';
import { ApiProblem } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { Notifier } from '../../core/ui/notifier';
import { FieldError } from '../../shared/field-error';
import { BUTTONS, FORM_FIELD } from '../../shared/material';

/** Admins see the team and invite agents by email. */
@Component({
  selector: 'hd-team',
  imports: [FormsModule, DatePipe, TranslocoPipe, FORM_FIELD, BUTTONS, FieldError],
  template: `
    <h1 class="text-2xl font-semibold mb-4">{{ 'nav.team' | transloco }}</h1>

    <form class="card flex flex-wrap items-start gap-3 mb-5" (ngSubmit)="invite()">
      <div class="flex-1 min-w-60">
        <mat-form-field>
          <mat-label>{{ 'team.inviteEmail' | transloco }}</mat-label>
          <input matInput type="email" name="email" [(ngModel)]="email" required />
        </mat-form-field>
        <hd-field-error [problem]="problem()" field="email" />
      </div>
      <button matButton="filled" type="submit" class="mt-1" [disabled]="busy() || !email">
        @if (busy()) {
          <mat-progress-spinner mode="indeterminate" diameter="18" />
        } @else {
          <mat-icon>mail</mat-icon>
        }
        {{ 'team.invite' | transloco }}
      </button>
    </form>

    <div class="grid lg:grid-cols-2 gap-5">
      <section class="card !p-0 overflow-hidden">
        <h2 class="font-semibold p-4">{{ 'team.members' | transloco }}</h2>
        <ul>
          @for (m of team.value() ?? []; track m.id) {
            <li
              class="flex items-center gap-3 px-4 py-3 border-t border-surface-100 dark:border-surface-800"
            >
              <div class="flex-1 min-w-0">
                <div class="font-medium">{{ m.fullName }}</div>
                <div class="text-sm text-surface-500 truncate">{{ m.email }}</div>
              </div>
              <span
                class="badge"
                [class]="
                  m.role === 'Admin'
                    ? 'bg-slate-800 text-white dark:bg-slate-200 dark:text-slate-900'
                    : 'bg-sky-100 text-sky-800 dark:bg-sky-900 dark:text-sky-100'
                "
                >{{ 'roles.' + m.role | transloco }}</span
              >
            </li>
          } @empty {
            @if (team.isLoading()) {
              <li class="px-4 pb-4"><div class="skeleton h-10"></div></li>
            }
          }
        </ul>
      </section>

      <section class="card !p-0 overflow-hidden">
        <h2 class="font-semibold p-4">{{ 'team.invitations' | transloco }}</h2>
        <ul>
          @for (i of invitations.value() ?? []; track i.id) {
            <li
              class="flex items-center gap-3 px-4 py-3 border-t border-surface-100 dark:border-surface-800"
            >
              <div class="flex-1 min-w-0">
                <div class="truncate">{{ i.email }}</div>
                <div class="text-sm text-surface-500">
                  {{ 'team.sent' | transloco }} {{ i.createdAt | date: 'mediumDate' }}
                </div>
              </div>
              <span
                class="badge"
                [class]="
                  i.accepted
                    ? 'bg-emerald-100 text-emerald-800 dark:bg-emerald-900 dark:text-emerald-100'
                    : 'bg-surface-100 text-surface-600 dark:bg-surface-800 dark:text-surface-300'
                "
                >{{ (i.accepted ? 'team.accepted' : 'team.pending') | transloco }}</span
              >
            </li>
          } @empty {
            <li class="px-4 pb-4 text-surface-500">
              @if (invitations.isLoading()) {
                <div class="skeleton h-10"></div>
              } @else {
                {{ 'team.noInvitations' | transloco }}
              }
            </li>
          }
        </ul>
      </section>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TeamPage {
  private readonly api = inject(HelpdeskApi);
  private readonly notifier = inject(Notifier);
  private readonly transloco = inject(TranslocoService);

  protected readonly team = rxResource({ stream: () => this.api.team() });
  protected readonly invitations = rxResource({ stream: () => this.api.invitations() });
  protected email = '';
  protected readonly busy = signal(false);
  protected readonly problem = signal<ApiProblem | null>(null);

  protected invite() {
    this.busy.set(true);
    this.problem.set(null);
    this.api.invite(this.email).subscribe({
      next: (invitation) => {
        this.busy.set(false);
        this.email = '';
        this.invitations.reload();
        this.notifier.show(
          this.transloco.translate('team.invited', { email: invitation.email }),
          'success',
        );
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.problem.set(toProblem(error));
      },
    });
  }
}
