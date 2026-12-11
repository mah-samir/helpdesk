import { HttpErrorResponse } from '@angular/common/http';
import { fieldError, toProblem } from './problem';

describe('toProblem', () => {
  it('reads the problem details the API sends', () => {
    const error = new HttpErrorResponse({
      status: 422,
      error: { title: 'This change is not allowed.', code: 'ticket.invalid_transition' },
    });
    expect(toProblem(error)).toMatchObject({ status: 422, code: 'ticket.invalid_transition' });
  });

  it('falls back to a network error when there is no response body', () => {
    expect(toProblem(new HttpErrorResponse({ status: 0 }))).toEqual({
      status: 0,
      title: 'errors.network',
    });
  });

  it('finds the first message for a field', () => {
    const problem = {
      status: 400,
      title: 'Invalid',
      errors: { subject: ['Required', 'Too short'] },
    };
    expect(fieldError(problem, 'subject')).toBe('Required');
    expect(fieldError(problem, 'email')).toBeNull();
  });
});
