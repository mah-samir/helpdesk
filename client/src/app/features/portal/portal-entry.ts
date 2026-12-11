import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Password } from 'primeng/password';
import { SelectButton } from 'primeng/selectbutton';
import { FormsModule } from '@angular/forms';
import { HelpdeskApi } from '../../core/api/helpdesk-api';
import { ApiProblem } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { AuthService } from '../../core/auth/auth.service';
import { FieldError } from '../../shared/field-error';
import { ProblemMessage } from '../../shared/problem-message';

type Mode = 'signIn' | 'register';

/** A company's public support page: customers sign in or create an account here. */
@Component({
  selector: 'hd-portal-entry',
  imports: [ReactiveFormsModule, FormsModule, TranslocoPipe, Button, InputText, Password, Message, SelectButton, FieldError, ProblemMessage],
  template: `
    <div class="card">
      @if (portal.error()) {
        <p-message severity="error">{{ 'portal.notFound' | transloco }}</p-message>
      } @else {
        <p class="text-sm text-surface-500">{{ 'portal.supportFor' | transloco }}</p>
        <h1 class="text-2xl font-semibold mb-6">{{ portal.value()?.name ?? '…' }}</h1>

        <p-selectbutton
          [options]="modes"
          [ngModel]="mode()"
          (ngModelChange)="mode.set($event)"
          optionValue="value"
          [allowEmpty]="false"
          styleClass="w-full mb-6"
        >
          <ng-template #item let-option>{{ option.label | transloco }}</ng-template>
        </p-selectbutton>

        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-4">
          <hd-problem-message [problem]="problem()" />
          @if (mode() === 'register') {
            <label class="field">
              <span>{{ 'fields.fullName' | transloco }}</span>
              <input pInputText formControlName="fullName" autocomplete="name" />
              <hd-field-error [problem]="problem()" field="fullName" />
            </label>
          }
          <label class="field">
            <span>{{ 'fields.email' | transloco }}</span>
            <input pInputText type="email" formControlName="email" autocomplete="email" />
            <hd-field-error [problem]="problem()" field="email" />
          </label>
          <label class="field">
            <span>{{ 'fields.password' | transloco }}</span>
            <p-password formControlName="password" [toggleMask]="true" [feedback]="false" styleClass="w-full" inputStyleClass="w-full" />
            @if (mode() === 'register') {
              <small class="text-surface-500">{{ 'auth.passwordHint' | transloco }}</small>
            }
            <hd-field-error [problem]="problem()" field="password" />
          </label>
          <p-button
            type="submit"
            [label]="(mode() === 'register' ? 'portal.createAccount' : 'auth.signIn') | transloco"
            [loading]="busy()"
            styleClass="w-full"
          />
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

  protected readonly portal = rxResource({ params: () => this.slug(), stream: ({ params }) => this.api.portal(params) });
  protected readonly modes = [
    { label: 'auth.signIn', value: 'signIn' },
    { label: 'portal.createAccount', value: 'register' },
  ];
  protected readonly mode = signal<Mode>('signIn');
  protected readonly busy = signal(false);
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
