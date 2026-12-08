import { Pipe, PipeTransform } from '@angular/core';

/**
 * Formats an API local date ("2026-12-09") without time zone shifts.
 * (new Date("2026-12-09") is UTC midnight, which is the previous day west of Greenwich.)
 */
@Pipe({ name: 'localDate' })
export class LocalDatePipe implements PipeTransform {
  transform(value: string | null | undefined, style: 'short' | 'long' = 'short'): string {
    if (!value) return '';
    const [year, month, day] = value.split('-').map(Number);
    const date = new Date(year, month - 1, day);
    return date.toLocaleDateString('en-GB', style === 'long'
      ? { weekday: 'long', day: 'numeric', month: 'long' }
      : { day: 'numeric', month: 'short', year: 'numeric' });
  }
}
