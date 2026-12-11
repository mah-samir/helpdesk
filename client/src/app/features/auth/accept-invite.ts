import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Password } from 'primeng/password';
import { ApiProblem } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { AuthService } from '../../core/auth/auth.service';
import { FieldError } from '../../shared/field-error';
import { ProblemMessage } from '../../shared/problem-message';

/** Where an invited agent lands from the email link (/accept-invite?token=...). */
@Component({
  selector: 'hd-accept-invite',
  imports: [ReactiveFormsModule, TranslocoPipe, Button, InputText, Password, Message, FieldError, ProblemMessage],
  template: `
    <div class="card">
      <h1 class="text-2xl font-semibold mb-1">{{ 'auth.acceptTitle' | transloco }}</h1>
      <p class="text-surface-500 mb-6">{{ 'auth.acceptSubtitle' | transloco }}</p>

      @if (!token()) {
        <p-message severity="error">{{ 'auth.inviteMissing' | transloco }}</p-message>
      } @else {
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-4">
          <hd-problem-message [problem]="problem()" />
          <label class="field">
            <span>{{ 'fields.fullName' | transloco }}</span>
            <input pInputText formControlName="fullName" autocomplete="name" />
            <hd-field-error [problem]="problem()" field="fullName" />
          </label>
          <label class="field">
            <span>{{ 'fields.password' | transloco }}</span>
            <p-password formControlName="password" [toggleMask]="true" [feedback]="false" styleClass="w-full" inputStyleClass="w-full" autocomplete="new-password" />
            <small class="text-surface-500">{{ 'auth.passwordHint' | transloco }}</small>
            <hd-field-error [problem]="problem()" field="password" />
          </label>
          <p-button type="submit" [label]="'auth.joinTeam' | transloco" [loading]="busy()" [disabled]="form.invalid" styleClass="w-full" />
        </form>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AcceptInvitePage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** From the query string, thanks to withComponentInputBinding(). */
  readonly token = input<string>();

  protected readonly form = inject(NonNullableFormBuilder).group({
    fullName: ['', Validators.required],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });
  protected readonly busy = signal(false);
  protected readonly problem = signal<ApiProblem | null>(null);

  protected submit() {
    const token = this.token();
    if (!token || this.form.invalid) return;
    this.busy.set(true);
    this.problem.set(null);
    this.auth.acceptInvitation({ token, ...this.form.getRawValue() }).subscribe({
      next: () => void this.router.navigateByUrl('/tickets'),
      error: (error: unknown) => {
        this.problem.set(toProblem(error));
        this.busy.set(false);
      },
    });
  }
}
