import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { ApiProblem } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { AuthService } from '../../core/auth/auth.service';
import { FieldError } from '../../shared/field-error';
import { BUTTONS, FORM_FIELD } from '../../shared/material';
import { ProblemMessage } from '../../shared/problem-message';

/** Where an invited agent lands from the email link (/accept-invite?token=...). */
@Component({
  selector: 'hd-accept-invite',
  imports: [ReactiveFormsModule, TranslocoPipe, FORM_FIELD, BUTTONS, FieldError, ProblemMessage],
  template: `
    <div class="card">
      <h1 class="text-2xl font-semibold mb-1">{{ 'auth.acceptTitle' | transloco }}</h1>
      <p class="text-surface-500 mb-6">{{ 'auth.acceptSubtitle' | transloco }}</p>

      @if (!token()) {
        <div class="alert-error" role="alert">{{ 'auth.inviteMissing' | transloco }}</div>
      } @else {
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-4">
          <hd-problem-message [problem]="problem()" />
          <mat-form-field>
            <mat-label>{{ 'fields.fullName' | transloco }}</mat-label>
            <input matInput formControlName="fullName" autocomplete="name" />
          </mat-form-field>
          <hd-field-error [problem]="problem()" field="fullName" />
          <mat-form-field>
            <mat-label>{{ 'fields.password' | transloco }}</mat-label>
            <input
              matInput
              [type]="showPassword() ? 'text' : 'password'"
              formControlName="password"
              autocomplete="new-password"
            />
            <button
              matIconButton
              matSuffix
              type="button"
              (click)="showPassword.set(!showPassword())"
              [attr.aria-label]="'common.showPassword' | transloco"
            >
              <mat-icon>{{ showPassword() ? 'visibility_off' : 'visibility' }}</mat-icon>
            </button>
            <mat-hint>{{ 'auth.passwordHint' | transloco }}</mat-hint>
          </mat-form-field>
          <hd-field-error [problem]="problem()" field="password" />
          <button
            matButton="filled"
            type="submit"
            class="w-full"
            [disabled]="busy() || form.invalid"
          >
            @if (busy()) {
              <mat-progress-spinner mode="indeterminate" diameter="18" />
            }
            {{ 'auth.joinTeam' | transloco }}
          </button>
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
  protected readonly showPassword = signal(false);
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
