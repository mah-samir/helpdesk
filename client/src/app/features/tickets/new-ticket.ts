import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { COMMA, ENTER } from '@angular/cdk/keycodes';
import { CdkTextareaAutosize } from '@angular/cdk/text-field';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import {
  MatChipGrid,
  MatChipInput,
  MatChipInputEvent,
  MatChipRemove,
  MatChipRow,
} from '@angular/material/chips';
import { MatOption, MatSelect } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { HelpdeskApi } from '../../core/api/helpdesk-api';
import { ApiProblem, TICKET_PRIORITIES, TicketPriority } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { FieldError } from '../../shared/field-error';
import { BUTTONS, FORM_FIELD } from '../../shared/material';
import { ProblemMessage } from '../../shared/problem-message';

@Component({
  selector: 'hd-new-ticket',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    TranslocoPipe,
    CdkTextareaAutosize,
    MatSelect,
    MatOption,
    MatChipGrid,
    MatChipRow,
    MatChipInput,
    MatChipRemove,
    FORM_FIELD,
    BUTTONS,
    FieldError,
    ProblemMessage,
  ],
  template: `
    <a routerLink=".." class="link text-sm inline-flex items-center gap-1 mb-3">
      <mat-icon class="flip-rtl !size-4 !text-base" aria-hidden="true">arrow_back</mat-icon>
      {{ 'common.back' | transloco }}
    </a>
    <h1 class="text-2xl font-semibold mb-4">{{ 'nav.newTicket' | transloco }}</h1>

    <form [formGroup]="form" (ngSubmit)="submit()" class="card flex flex-col gap-4 max-w-2xl">
      <hd-problem-message [problem]="problem()" />
      <mat-form-field>
        <mat-label>{{ 'fields.subject' | transloco }}</mat-label>
        <input matInput formControlName="subject" maxlength="200" />
      </mat-form-field>
      <hd-field-error [problem]="problem()" field="subject" />
      <mat-form-field>
        <mat-label>{{ 'fields.description' | transloco }}</mat-label>
        <textarea
          matInput
          formControlName="description"
          cdkTextareaAutosize
          cdkAutosizeMinRows="6"
        ></textarea>
      </mat-form-field>
      <hd-field-error [problem]="problem()" field="description" />
      <div class="grid sm:grid-cols-2 gap-4">
        <mat-form-field>
          <mat-label>{{ 'fields.priority' | transloco }}</mat-label>
          <mat-select formControlName="priority">
            @for (p of priorities; track p) {
              <mat-option [value]="p">{{ 'priority.' + p | transloco }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ 'fields.category' | transloco }}</mat-label>
          <mat-select formControlName="categoryId">
            <mat-option [value]="null">{{ 'common.none' | transloco }}</mat-option>
            @for (c of categories.value() ?? []; track c.id) {
              <mat-option [value]="c.id">{{ c.name }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
      </div>
      <mat-form-field>
        <mat-label>{{ 'fields.tags' | transloco }}</mat-label>
        <mat-chip-grid
          #tagGrid
          formControlName="tags"
          [attr.aria-label]="'fields.tags' | transloco"
        >
          @for (tag of form.controls.tags.value; track tag) {
            <mat-chip-row (removed)="removeTag(tag)">
              {{ tag }}
              <button matChipRemove type="button" [attr.aria-label]="'common.remove' | transloco">
                <mat-icon>cancel</mat-icon>
              </button>
            </mat-chip-row>
          }
          <input
            [matChipInputFor]="tagGrid"
            [matChipInputSeparatorKeyCodes]="separators"
            (matChipInputTokenEnd)="addTag($event)"
          />
        </mat-chip-grid>
        <mat-hint>{{ 'tickets.tagsHint' | transloco }}</mat-hint>
      </mat-form-field>
      <hd-field-error [problem]="problem()" field="tags" />
      <div class="flex justify-end">
        <button matButton="filled" type="submit" [disabled]="busy() || form.invalid">
          @if (busy()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" />
          } @else {
            <mat-icon class="flip-rtl">send</mat-icon>
          }
          {{ 'tickets.submit' | transloco }}
        </button>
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
  protected readonly separators = [ENTER, COMMA] as const;
  protected readonly busy = signal(false);
  protected readonly problem = signal<ApiProblem | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    subject: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', Validators.required],
    priority: ['Normal' as TicketPriority],
    categoryId: [null as string | null],
    tags: [[] as string[], Validators.maxLength(5)],
  });

  protected addTag(event: MatChipInputEvent) {
    const tag = event.value.trim();
    const tags = this.form.controls.tags.value;
    if (tag && !tags.includes(tag)) this.form.controls.tags.setValue([...tags, tag]);
    event.chipInput.clear();
  }

  protected removeTag(tag: string) {
    this.form.controls.tags.setValue(this.form.controls.tags.value.filter((t) => t !== tag));
  }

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
