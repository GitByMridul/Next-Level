import { LocalDatePipe } from './local-date.pipe';

describe('LocalDatePipe', () => {
  const pipe = new LocalDatePipe();

  it('keeps the calendar date (no UTC shift)', () => {
    expect(pipe.transform('2026-12-09')).toBe('9 Dec 2026');
  });

  it('formats the long style with the weekday', () => {
    expect(pipe.transform('2026-12-09', 'long')).toBe('Wednesday 9 December');
  });

  it('returns empty text for no value', () => {
    expect(pipe.transform(null)).toBe('');
  });
});
