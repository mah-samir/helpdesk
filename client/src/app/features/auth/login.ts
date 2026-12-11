import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { ApiProblem } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { AuthService } from '../../core/auth/auth.service';
import { BUTTONS, FORM_FIELD } from '../../shared/material';
import { ProblemMessage } from '../../shared/problem-message';

@Component({
  selector: 'hd-login',
  imports: [ReactiveFormsModule, RouterLink, TranslocoPipe, FORM_FIELD, BUTTONS, ProblemMessage],
  template: `
    <div class="card">
      <h1 class="text-2xl font-semibold mb-1">{{ 'auth.signInTitle' | transloco }}</h1>
      <p class="text-surface-500 mb-6">{{ 'auth.signInSubtitle' | transloco }}</p>

      <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-4">
        <hd-problem-message [problem]="problem()" />
        <mat-form-field>
          <mat-label>{{ 'fields.email' | transloco }}</mat-label>
          <input matInput formControlName="email" type="email" autocomplete="email" />
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ 'fields.password' | transloco }}</mat-label>
          <input
            matInput
            [type]="showPassword() ? 'text' : 'password'"
            formControlName="password"
            autocomplete="current-password"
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
        </mat-form-field>
        <button matButton="filled" type="submit" class="w-full" [disabled]="busy() || form.invalid">
          @if (busy()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" />
          }
          {{ 'auth.signIn' | transloco }}
        </button>
      </form>

      <p class="mt-6 text-sm text-surface-500">
        {{ 'auth.noCompany' | transloco }}
        <a routerLink="/register" class="link">{{ 'auth.createCompany' | transloco }}</a>
      </p>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });
  protected readonly busy = signal(false);
  protected readonly showPassword = signal(false);
  protected readonly problem = signal<ApiProblem | null>(null);

  protected submit() {
    if (this.form.invalid) return;
    this.busy.set(true);
    this.problem.set(null);
    const { email, password } = this.form.getRawValue();
    this.auth.login(email, password).subscribe({
      next: () => void this.router.navigateByUrl(this.auth.homeUrl()),
      error: (error: unknown) => {
        this.problem.set(toProblem(error));
        this.busy.set(false);
      },
    });
  }
}
