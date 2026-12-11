import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Password } from 'primeng/password';
import { ApiProblem } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { AuthService } from '../../core/auth/auth.service';
import { ProblemMessage } from '../../shared/problem-message';

@Component({
  selector: 'hd-login',
  imports: [ReactiveFormsModule, RouterLink, TranslocoPipe, Button, InputText, Password, ProblemMessage],
  template: `
    <div class="card">
      <h1 class="text-2xl font-semibold mb-1">{{ 'auth.signInTitle' | transloco }}</h1>
      <p class="text-surface-500 mb-6">{{ 'auth.signInSubtitle' | transloco }}</p>

      <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-4">
        <hd-problem-message [problem]="problem()" />
        <label class="field">
          <span>{{ 'fields.email' | transloco }}</span>
          <input pInputText type="email" formControlName="email" autocomplete="email" />
        </label>
        <label class="field">
          <span>{{ 'fields.password' | transloco }}</span>
          <p-password formControlName="password" [feedback]="false" [toggleMask]="true" styleClass="w-full" inputStyleClass="w-full" autocomplete="current-password" />
        </label>
        <p-button type="submit" [label]="'auth.signIn' | transloco" [loading]="busy()" [disabled]="form.invalid" styleClass="w-full" />
      </form>

      <p class="mt-6 text-sm text-surface-500">
        {{ 'auth.noCompany' | transloco }} <a routerLink="/register" class="link">{{ 'auth.createCompany' | transloco }}</a>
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
