import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Password } from 'primeng/password';
import { ApiProblem } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { AuthService } from '../../core/auth/auth.service';
import { FieldError } from '../../shared/field-error';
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
  imports: [ReactiveFormsModule, RouterLink, TranslocoPipe, Button, InputText, Password, FieldError, ProblemMessage],
  template: `
    <div class="card">
      <h1 class="text-2xl font-semibold mb-1">{{ 'auth.registerTitle' | transloco }}</h1>
      <p class="text-surface-500 mb-6">{{ 'auth.registerSubtitle' | transloco }}</p>

      <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-4">
        <hd-problem-message [problem]="problem()" />
        <label class="field">
          <span>{{ 'fields.companyName' | transloco }}</span>
          <input pInputText formControlName="companyName" />
          <hd-field-error [problem]="problem()" field="companyName" />
        </label>
        <label class="field">
          <span>{{ 'fields.slug' | transloco }}</span>
          <input pInputText formControlName="slug" dir="ltr" />
          <small class="text-surface-500" dir="ltr">/portal/{{ form.controls.slug.value || '…' }}</small>
          <hd-field-error [problem]="problem()" field="slug" />
        </label>
        <label class="field">
          <span>{{ 'fields.fullName' | transloco }}</span>
          <input pInputText formControlName="fullName" autocomplete="name" />
          <hd-field-error [problem]="problem()" field="fullName" />
        </label>
        <label class="field">
          <span>{{ 'fields.email' | transloco }}</span>
          <input pInputText type="email" formControlName="email" autocomplete="email" />
          <hd-field-error [problem]="problem()" field="email" />
        </label>
        <label class="field">
          <span>{{ 'fields.password' | transloco }}</span>
          <p-password formControlName="password" [toggleMask]="true" [feedback]="false" styleClass="w-full" inputStyleClass="w-full" autocomplete="new-password" />
          <small class="text-surface-500">{{ 'auth.passwordHint' | transloco }}</small>
          <hd-field-error [problem]="problem()" field="password" />
        </label>
        <p-button type="submit" [label]="'auth.createCompany' | transloco" [loading]="busy()" [disabled]="form.invalid" styleClass="w-full" />
      </form>

      <p class="mt-6 text-sm text-surface-500">
        {{ 'auth.haveAccount' | transloco }} <a routerLink="/login" class="link">{{ 'auth.signIn' | transloco }}</a>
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
