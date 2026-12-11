import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { Message } from 'primeng/message';
import { ApiProblem } from '../core/api/models';

/** A banner for an API error that isn't about one field (wrong password, conflict, network). */
@Component({
  selector: 'hd-problem-message',
  imports: [Message, TranslocoPipe],
  template: `@if (text(); as text) {
    <p-message severity="error">{{ text.startsWith('errors.') ? (text | transloco) : text }}</p-message>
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
