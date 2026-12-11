import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ApiProblem } from '../core/api/models';
import { fieldError } from '../core/api/problem';

/** The API's validation message for one form field. The API already translates it. */
@Component({
  selector: 'hd-field-error',
  template: `@if (message()) {
    <small class="text-red-600 dark:text-red-400">{{ message() }}</small>
  }`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FieldError {
  readonly problem = input<ApiProblem | null>(null);
  readonly field = input.required<string>();
  protected readonly message = computed(() => fieldError(this.problem(), this.field()));
}
