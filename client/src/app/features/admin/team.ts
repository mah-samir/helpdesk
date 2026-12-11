import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { HelpdeskApi } from '../../core/api/helpdesk-api';
import { ApiProblem } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { FieldError } from '../../shared/field-error';

/** Admins see the team and invite agents by email. */
@Component({
  selector: 'hd-team',
  imports: [FormsModule, DatePipe, TranslocoPipe, Button, InputText, TableModule, Tag, FieldError],
  template: `
    <h1 class="text-2xl font-semibold mb-4">{{ 'nav.team' | transloco }}</h1>

    <form class="card flex flex-wrap items-start gap-2 mb-5" (ngSubmit)="invite()">
      <div class="flex flex-col gap-1 flex-1 min-w-60">
        <input pInputText type="email" name="email" [(ngModel)]="email" [placeholder]="'team.inviteEmail' | transloco" required />
        <hd-field-error [problem]="problem()" field="email" />
      </div>
      <p-button type="submit" icon="pi pi-envelope" [label]="'team.invite' | transloco" [loading]="busy()" [disabled]="!email" />
    </form>

    <div class="grid lg:grid-cols-2 gap-5">
      <section class="card !p-0 overflow-hidden">
        <h2 class="font-semibold p-4">{{ 'team.members' | transloco }}</h2>
        <p-table [value]="team.value() ?? []" [loading]="team.isLoading()">
          <ng-template #body let-m>
            <tr>
              <td>
                <div class="font-medium">{{ m.fullName }}</div>
                <div class="text-sm text-surface-500">{{ m.email }}</div>
              </td>
              <td class="text-end"><p-tag [value]="'roles.' + m.role | transloco" [severity]="m.role === 'Admin' ? 'contrast' : 'info'" /></td>
            </tr>
          </ng-template>
        </p-table>
      </section>

      <section class="card !p-0 overflow-hidden">
        <h2 class="font-semibold p-4">{{ 'team.invitations' | transloco }}</h2>
        <p-table [value]="invitations.value() ?? []" [loading]="invitations.isLoading()">
          <ng-template #body let-i>
            <tr>
              <td>
                <div>{{ i.email }}</div>
                <div class="text-sm text-surface-500">{{ 'team.sent' | transloco }} {{ i.createdAt | date: 'mediumDate' }}</div>
              </td>
              <td class="text-end">
                <p-tag [value]="(i.accepted ? 'team.accepted' : 'team.pending') | transloco" [severity]="i.accepted ? 'success' : 'secondary'" />
              </td>
            </tr>
          </ng-template>
          <ng-template #emptymessage>
            <tr><td class="text-surface-500">{{ 'team.noInvitations' | transloco }}</td></tr>
          </ng-template>
        </p-table>
      </section>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TeamPage {
  private readonly api = inject(HelpdeskApi);
  private readonly messages = inject(MessageService);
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
        this.messages.add({ severity: 'success', summary: this.transloco.translate('team.invited', { email: invitation.email }) });
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.problem.set(toProblem(error));
      },
    });
  }
}
