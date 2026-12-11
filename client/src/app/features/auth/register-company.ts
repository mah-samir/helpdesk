import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { ApiProblem } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { AuthService } from '../../core/auth/auth.service';
import { FieldError } from '../../shared/field-error';
import { BUTTONS, FORM_FIELD } from '../../shared/material';
import { ProblemMessage } from '../../shared/problem-message';

/** Turns "Nile Tech Ltd." into "nile-tech-ltd" for the portal address. */
export function slugify(value: string): string {
  return value
    .toLowerCase()
    .normalize('NFKD')
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .slice(0, 40);
}

@Component({
  selector: 'hd-register-company',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    TranslocoPipe,
    FORM_FIELD,
    BUTTONS,
    FieldError,
    ProblemMessage,
  ],
  template: `
    <div class="card">
      <h1 class="text-2xl font-semibold mb-1">{{ 'auth.registerTitle' | transloco }}</h1>
      <p class="text-surface-500 mb-6">{{ 'auth.registerSubtitle' | transloco }}</p>

      <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-4">
        <hd-problem-message [problem]="problem()" />
        <mat-form-field>
          <mat-label>{{ 'fields.companyName' | transloco }}</mat-label>
          <input matInput formControlName="companyName" />
        </mat-form-field>
        <hd-field-error [problem]="problem()" field="companyName" />
        <mat-form-field>
          <mat-label>{{ 'fields.slug' | transloco }}</mat-label>
          <input matInput formControlName="slug" dir="ltr" />
          <mat-hint dir="ltr">/portal/{{ form.controls.slug.value || '…' }}</mat-hint>
        </mat-form-field>
        <hd-field-error [problem]="problem()" field="slug" />
        <mat-form-field>
          <mat-label>{{ 'fields.fullName' | transloco }}</mat-label>
          <input matInput formControlName="fullName" autocomplete="name" />
        </mat-form-field>
        <hd-field-error [problem]="problem()" field="fullName" />
        <mat-form-field>
          <mat-label>{{ 'fields.email' | transloco }}</mat-label>
          <input matInput formControlName="email" type="email" autocomplete="email" />
        </mat-form-field>
        <hd-field-error [problem]="problem()" field="email" />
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
        <button matButton="filled" type="submit" class="w-full" [disabled]="busy() || form.invalid">
          @if (busy()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" />
          }
          {{ 'auth.createCompany' | transloco }}
        </button>
      </form>

      <p class="mt-6 text-sm text-surface-500">
        {{ 'auth.haveAccount' | transloco }}
        <a routerLink="/login" class="link">{{ 'auth.signIn' | transloco }}</a>
      </p>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RegisterCompanyPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly form = inject(NonNullableFormBuilder).group({
    companyName: ['', [Validators.required, Validators.maxLength(100)]],
    slug: ['', [Validators.required, Validators.pattern(/^[a-z0-9]+(-[a-z0-9]+)*$/)]],
    fullName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });
  protected readonly busy = signal(false);
  protected readonly showPassword = signal(false);
  protected readonly problem = signal<ApiProblem | null>(null);

  constructor() {
    // Suggest a portal address from the company name until the user edits it themselves.
    this.form.controls.companyName.valueChanges.pipe(takeUntilDestroyed()).subscribe((name) => {
      if (!this.form.controls.slug.dirty) {
        this.form.controls.slug.setValue(slugify(name));
      }
    });
  }

  protected submit() {
    if (this.form.invalid) return;
    this.busy.set(true);
    this.problem.set(null);
    this.auth.registerCompany(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigateByUrl('/tickets'),
      error: (error: unknown) => {
        this.problem.set(toProblem(error));
        this.busy.set(false);
      },
    });
  }
}
