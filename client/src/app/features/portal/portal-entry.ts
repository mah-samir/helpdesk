import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { MatButtonToggle, MatButtonToggleGroup } from '@angular/material/button-toggle';
import { TranslocoPipe } from '@jsverse/transloco';
import { HelpdeskApi } from '../../core/api/helpdesk-api';
import { ApiProblem } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { AuthService } from '../../core/auth/auth.service';
import { FieldError } from '../../shared/field-error';
import { BUTTONS, FORM_FIELD } from '../../shared/material';
import { ProblemMessage } from '../../shared/problem-message';

type Mode = 'signIn' | 'register';

/** A company's public support page: customers sign in or create an account here. */
@Component({
  selector: 'hd-portal-entry',
  imports: [
    ReactiveFormsModule,
    TranslocoPipe,
    MatButtonToggleGroup,
    MatButtonToggle,
    FORM_FIELD,
    BUTTONS,
    FieldError,
    ProblemMessage,
  ],
  template: `
    <div class="card">
      @if (portal.error()) {
        <div class="alert-error" role="alert">{{ 'portal.notFound' | transloco }}</div>
      } @else {
        <p class="text-sm text-surface-500">{{ 'portal.supportFor' | transloco }}</p>
        <h1 class="text-2xl font-semibold mb-6">{{ portal.value()?.name ?? '…' }}</h1>

        <mat-button-toggle-group
          class="w-full mb-6"
          [value]="mode()"
          (change)="mode.set($event.value)"
          [hideSingleSelectionIndicator]="true"
          [attr.aria-label]="'portal.supportFor' | transloco"
        >
          @for (option of modes; track option.value) {
            <mat-button-toggle class="flex-1" [value]="option.value">{{
              option.label | transloco
            }}</mat-button-toggle>
          }
        </mat-button-toggle-group>

        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-4">
          <hd-problem-message [problem]="problem()" />
          @if (mode() === 'register') {
            <mat-form-field>
              <mat-label>{{ 'fields.fullName' | transloco }}</mat-label>
              <input matInput formControlName="fullName" autocomplete="name" />
            </mat-form-field>
            <hd-field-error [problem]="problem()" field="fullName" />
          }
          <mat-form-field>
            <mat-label>{{ 'fields.email' | transloco }}</mat-label>
            <input matInput type="email" formControlName="email" autocomplete="email" />
          </mat-form-field>
          <hd-field-error [problem]="problem()" field="email" />
          <mat-form-field>
            <mat-label>{{ 'fields.password' | transloco }}</mat-label>
            <input
              matInput
              [type]="showPassword() ? 'text' : 'password'"
              formControlName="password"
              [autocomplete]="mode() === 'register' ? 'new-password' : 'current-password'"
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
            @if (mode() === 'register') {
              <mat-hint>{{ 'auth.passwordHint' | transloco }}</mat-hint>
            }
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
            {{ (mode() === 'register' ? 'portal.createAccount' : 'auth.signIn') | transloco }}
          </button>
        </form>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PortalEntryPage {
  private readonly api = inject(HelpdeskApi);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly slug = input.required<string>();

  protected readonly portal = rxResource({
    params: () => this.slug(),
    stream: ({ params }) => this.api.portal(params),
  });
  protected readonly modes: { label: string; value: Mode }[] = [
    { label: 'auth.signIn', value: 'signIn' },
    { label: 'portal.createAccount', value: 'register' },
  ];
  protected readonly mode = signal<Mode>('signIn');
  protected readonly busy = signal(false);
  protected readonly showPassword = signal(false);
  protected readonly problem = signal<ApiProblem | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    fullName: [''],
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected submit() {
    const { fullName, email, password } = this.form.getRawValue();
    const request =
      this.mode() === 'register'
        ? this.auth.registerCustomer({ tenantSlug: this.slug(), fullName, email, password })
        : this.auth.login(email, password);

    this.busy.set(true);
    this.problem.set(null);
    request.subscribe({
      next: () => void this.router.navigateByUrl(this.auth.homeUrl()),
      error: (error: unknown) => {
        this.problem.set(toProblem(error));
        this.busy.set(false);
      },
    });
  }
}
