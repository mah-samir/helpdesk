import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { ApiProblem } from '../core/api/models';

/** A banner for an API error that isn't about one field (wrong password, conflict, network). */
@Component({
  selector: 'hd-problem-message',
  imports: [TranslocoPipe],
  template: `@if (text(); as text) {
    <div class="alert-error" role="alert">
      {{ text.startsWith('errors.') ? (text | transloco) : text }}
    </div>
  }`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProblemMessage {
  readonly problem = input<ApiProblem | null>(null);

  protected readonly text = computed(() => {
    const problem = this.problem();
    if (!problem || (problem.errors && Object.keys(problem.errors).length > 0)) return null;
    return problem.detail ?? problem.title;
  });
}
