import { ChangeDetectionStrategy, Component, effect, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { HelpdeskApi } from '../../core/api/helpdesk-api';
import { ApiProblem, SlaPolicy } from '../../core/api/models';
import { toProblem } from '../../core/api/problem';
import { Notifier } from '../../core/ui/notifier';
import { BUTTONS, FORM_FIELD } from '../../shared/material';
import { ProblemMessage } from '../../shared/problem-message';
import { PriorityTag } from '../../shared/ticket-badges';

/** Company settings: ticket categories and the response and resolution targets per priority. */
@Component({
  selector: 'hd-settings',
  imports: [FormsModule, TranslocoPipe, FORM_FIELD, BUTTONS, PriorityTag, ProblemMessage],
  template: `
    <h1 class="text-2xl font-semibold mb-4">{{ 'nav.settings' | transloco }}</h1>

    <div class="grid lg:grid-cols-[1fr_22rem] gap-5 items-start">
      <section class="card">
        <h2 class="font-semibold mb-1">{{ 'settings.slaTitle' | transloco }}</h2>
        <p class="text-sm text-surface-500 mb-4">{{ 'settings.slaHelp' | transloco }}</p>
        <hd-problem-message [problem]="slaProblem()" />

        <div class="grid grid-cols-[7rem_1fr_1fr] gap-3 items-center text-sm">
          <span></span>
          <span class="text-surface-500">{{ 'settings.firstResponse' | transloco }}</span>
          <span class="text-surface-500">{{ 'settings.resolution' | transloco }}</span>
          @for (p of policies(); track p.priority; let i = $index) {
            <hd-priority-tag [priority]="p.priority" />
            @for (field of targetFields; track field) {
              <mat-form-field>
                <input
                  matInput
                  type="number"
                  min="1"
                  [name]="p.priority + field"
                  [ngModel]="p[field]"
                  (ngModelChange)="edit(i, field, $event)"
                  [attr.aria-label]="
                    ('priority.' + p.priority | transloco) +
                    ' · ' +
                    (field === 'firstResponseMinutes'
                      ? 'settings.firstResponse'
                      : ('settings.resolution' | transloco))
                  "
                />
                <span matTextSuffix>{{ 'dashboard.minutes' | transloco }}</span>
              </mat-form-field>
            }
          }
        </div>
        <div class="flex justify-end mt-4">
          <button matButton="filled" type="button" [disabled]="savingSla()" (click)="saveSla()">
            @if (savingSla()) {
              <mat-progress-spinner mode="indeterminate" diameter="18" />
            } @else {
              <mat-icon>check</mat-icon>
            }
            {{ 'common.save' | transloco }}
          </button>
        </div>
      </section>

      <section class="card">
        <h2 class="font-semibold mb-3">{{ 'settings.categories' | transloco }}</h2>
        <ul class="flex flex-col gap-1 mb-4">
          @for (c of categories.value(); track c.id) {
            <li
              class="flex items-center gap-2 rounded px-2 py-1.5 bg-surface-50 dark:bg-surface-800"
            >
              <mat-icon class="!size-4 !text-base text-surface-400" aria-hidden="true"
                >sell</mat-icon
              >
              {{ c.name }}
            </li>
          }
        </ul>
        <form class="flex items-start gap-2" (ngSubmit)="addCategory()">
          <mat-form-field class="flex-1">
            <mat-label>{{ 'settings.newCategory' | transloco }}</mat-label>
            <input matInput name="category" [(ngModel)]="newCategory" />
          </mat-form-field>
          <button
            matIconButton
            type="submit"
            class="mt-1"
            [disabled]="!newCategory.trim()"
            [attr.aria-label]="'settings.addCategory' | transloco"
          >
            <mat-icon>add</mat-icon>
          </button>
        </form>
      </section>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsPage {
  private readonly api = inject(HelpdeskApi);
  private readonly notifier = inject(Notifier);
  private readonly transloco = inject(TranslocoService);

  protected readonly categories = rxResource({ stream: () => this.api.categories() });
  private readonly savedPolicies = rxResource({ stream: () => this.api.slaPolicies() });

  /** Editable copy of the targets, reset whenever they're loaded from the API. */
  protected readonly policies = signal<SlaPolicy[]>([]);
  protected readonly savingSla = signal(false);
  protected readonly slaProblem = signal<ApiProblem | null>(null);
  protected readonly targetFields = ['firstResponseMinutes', 'resolutionMinutes'] as const;
  protected newCategory = '';

  constructor() {
    effect(() => this.policies.set(structuredClone(this.savedPolicies.value() ?? [])));
  }

  protected edit(
    index: number,
    field: 'firstResponseMinutes' | 'resolutionMinutes',
    value: number,
  ) {
    this.policies.update((list) =>
      list.map((p, i) => (i === index ? { ...p, [field]: value } : p)),
    );
  }

  protected saveSla() {
    this.savingSla.set(true);
    this.slaProblem.set(null);
    this.api.updateSlaPolicies(this.policies()).subscribe({
      next: () => {
        this.savingSla.set(false);
        this.savedPolicies.reload();
        this.notifier.show(this.transloco.translate('settings.saved'), 'success');
      },
      error: (error: unknown) => {
        this.savingSla.set(false);
        this.slaProblem.set(toProblem(error));
      },
    });
  }

  protected addCategory() {
    const name = this.newCategory.trim();
    if (!name) return;
    this.api.createCategory(name).subscribe({
      next: () => {
        this.newCategory = '';
        this.categories.reload();
      },
      error: (error: unknown) => this.notifier.show(toProblem(error).title, 'error'),
    });
  }
}
