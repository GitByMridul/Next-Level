import { HttpErrorResponse } from '@angular/common/http';

import { errorMessage } from './errors';

describe('errorMessage', () => {
  it('joins validation errors from ProblemDetails', () => {
    const error = new HttpErrorResponse({ status: 400, error: { title: 'Invalid', errors: { Date: ["You can't complete a quest in the future."] } } });

    expect(errorMessage(error)).toBe("You can't complete a quest in the future.");
  });

  it('prefers detail over title', () => {
    const error = new HttpErrorResponse({ status: 409, error: { title: 'Quest is inactive.', detail: 'Reactivate it first.' } });

    expect(errorMessage(error)).toBe('Reactivate it first.');
  });

  it('explains an unreachable server', () => {
    expect(errorMessage(new HttpErrorResponse({ status: 0 }))).toContain('Can’t reach the server');
  });

  it('falls back for unknown errors', () => {
    expect(errorMessage(new Error('boom'), 'Fallback.')).toBe('Fallback.');
  });
});
