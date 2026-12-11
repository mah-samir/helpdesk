import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AutoComplete } from 'primeng/autocomplete';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Select } from 'primeng/select';
import { Textarea } from 'primeng/textarea';
import { HelpdeskApi } from '../../core/api/helpdesk-api';
import { ApiProblem, TICKET_PRIORITIES, TicketPriority } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { FieldError } from '../../shared/field-error';
import { ProblemMessage } from '../../shared/problem-message';

@Component({
  selector: 'hd-new-ticket',
  imports: [ReactiveFormsModule, RouterLink, TranslocoPipe, AutoComplete, Button, InputText, Select, Textarea, FieldError, ProblemMessage],
  template: `
    <a routerLink=".." class="link text-sm inline-flex items-center gap-1 mb-3"><i class="pi pi-arrow-left rtl:rotate-180"></i> {{ 'common.back' | transloco }}</a>
    <h1 class="text-2xl font-semibold mb-4">{{ 'nav.newTicket' | transloco }}</h1>

    <form [formGroup]="form" (ngSubmit)="submit()" class="card flex flex-col gap-4 max-w-2xl">
      <hd-problem-message [problem]="problem()" />
      <label class="field">
        <span>{{ 'fields.subject' | transloco }}</span>
        <input pInputText formControlName="subject" maxlength="200" />
        <hd-field-error [problem]="problem()" field="subject" />
      </label>
      <label class="field">
        <span>{{ 'fields.description' | transloco }}</span>
        <textarea pTextarea formControlName="description" rows="6" [autoResize]="true"></textarea>
        <hd-field-error [problem]="problem()" field="description" />
      </label>
      <div class="grid sm:grid-cols-2 gap-4">
        <label class="field">
          <span>{{ 'fields.priority' | transloco }}</span>
          <p-select formControlName="priority" [options]="priorities" styleClass="w-full">
            <ng-template #selectedItem let-p>{{ 'priority.' + p | transloco }}</ng-template>
            <ng-template #item let-p>{{ 'priority.' + p | transloco }}</ng-template>
          </p-select>
        </label>
        <label class="field">
          <span>{{ 'fields.category' | transloco }}</span>
          <p-select
            formControlName="categoryId"
            [options]="categories.value() ?? []"
            optionLabel="name"
            optionValue="id"
            [showClear]="true"
            [placeholder]="'common.none' | transloco"
            styleClass="w-full"
          />
        </label>
      </div>
      <label class="field">
        <span>{{ 'fields.tags' | transloco }}</span>
        <p-autocomplete formControlName="tags" [multiple]="true" [typeahead]="false" [suggestions]="[]" styleClass="w-full" inputStyleClass="w-full" />
        <small class="text-surface-500">{{ 'tickets.tagsHint' | transloco }}</small>
        <hd-field-error [problem]="problem()" field="tags" />
      </label>
      <div class="flex justify-end">
        <p-button type="submit" [label]="'tickets.submit' | transloco" icon="pi pi-send" [loading]="busy()" [disabled]="form.invalid" />
      </div>
    </form>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NewTicketPage {
  private readonly api = inject(HelpdeskApi);
  private readonly router = inject(Router);

  protected readonly priorities = TICKET_PRIORITIES;
  protected readonly categories = rxResource({ stream: () => this.api.categories() });
  protected readonly busy = signal(false);
  protected readonly problem = signal<ApiProblem | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    subject: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', Validators.required],
    priority: ['Normal' as TicketPriority],
    categoryId: [null as string | null],
    tags: [[] as string[], Validators.maxLength(5)],
  });

  protected submit() {
    if (this.form.invalid) return;
    this.busy.set(true);
    this.problem.set(null);
    this.api.createTicket(this.form.getRawValue()).subscribe({
      next: (ticket) => void this.router.navigate(['/tickets', ticket.id]),
      error: (error: unknown) => {
        this.problem.set(toProblem(error));
        this.busy.set(false);
      },
    });
  }
}
