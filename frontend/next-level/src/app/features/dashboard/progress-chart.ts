import { DecimalPipe } from '@angular/common';
import { Component, effect, inject, signal, untracked } from '@angular/core';

import { ApiService } from '../../core/api.service';
import { CelebrationService } from '../../core/celebration.service';
import { errorMessage } from '../../core/errors';
import { Progress, ProgressRange } from '../../core/models';
import { LocalDatePipe } from '../../shared/local-date.pipe';

const RANGES: { value: ProgressRange; label: string }[] = [
  { value: 'Week', label: 'Weekly' },
  { value: 'Month', label: 'Monthly' },
  { value: 'Overall', label: 'Overall' },
];

/** Axis label under a bar. Month view labels only day 1 and every 5th day, so 31 labels don't collide. */
export function bucketLabel(range: ProgressRange, start: string): string {
  const [year, month, day] = start.split('-').map(Number);
  const date = new Date(year, month - 1, day);
  if (range === 'Week') return date.toLocaleDateString('en-GB', { weekday: 'short' });
  if (range === 'Month') return day === 1 || day % 5 === 0 ? String(day) : '';
  return date.toLocaleDateString('en-GB', month === 1 ? { month: 'short', year: '2-digit' } : { month: 'short' });
}

/** XP earned per day (week, month) or per month (overall). The server does the bucketing in the player's time zone. */
@Component({
  selector: 'app-progress-chart',
  imports: [DecimalPipe, LocalDatePipe],
  template: `
    <div class="section-head">
      <h2 id="progress-title">Progress</h2>
      <div class="tabs progress__tabs" role="radiogroup" aria-label="Chart range">
        @for (r of ranges; track r.value) {
          <button type="button" class="tab" role="radio" [attr.aria-checked]="range() === r.value" (click)="range.set(r.value)">{{ r.label }}</button>
        }
      </div>
    </div>

    <div class="card progress">
      @if (error()) {
        <p class="meta" role="alert">{{ error() }}</p>
      } @else if (data(); as d) {
        <p class="progress__total">
          <span class="figure">{{ d.totalXp | number }}</span> XP
          <span class="meta">· {{ d.totalCompletions }} {{ d.totalCompletions === 1 ? 'quest' : 'quests' }} done</span>
        </p>
        @let max = maxXp(d);
        <ol class="progress__bars" role="list" [class.is-dense]="d.buckets.length > 14" [attr.aria-label]="'XP per ' + (d.range === 'Overall' ? 'month' : 'day')">
          @for (b of d.buckets; track b.start) {
            <li class="progress__col" tabindex="0">
              <span class="progress__bar" [class.is-empty]="b.xp === 0" [style.height.%]="(b.xp / max) * 100"></span>
              <span class="progress__label" aria-hidden="true">{{ label(d.range, b.start) }}</span>
              <span class="progress__tip">
                {{ d.range === 'Overall' ? label('Overall', b.start) : (b.start | localDate) }}: {{ b.xp | number }} XP, {{ b.completions }} done
              </span>
            </li>
          }
        </ol>
      } @else {
        <div class="skeleton" style="height: 180px" aria-busy="true" aria-label="Loading progress"></div>
      }
    </div>
  `,
  styleUrl: './progress-chart.css',
})
export class ProgressChart {
  private readonly api = inject(ApiService);
  private readonly celebration = inject(CelebrationService);

  protected readonly ranges = RANGES;
  protected readonly range = signal<ProgressRange>('Week');
  protected readonly data = signal<Progress | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly label = bucketLabel;

  constructor() {
    // Reload when the range changes or progress changes anywhere (a quest ticked off).
    effect(() => {
      const range = this.range();
      this.celebration.progressVersion();
      untracked(() => {
        this.error.set(null);
        this.api.progress(range).subscribe({
          next: (data) => { if (this.range() === range) this.data.set(data); }, // ignore a slower, older range
          error: (err: unknown) => this.error.set(errorMessage(err, 'Could not load your progress.')),
        });
      });
    });
  }

  protected maxXp(d: Progress): number {
    return Math.max(1, ...d.buckets.map((b) => b.xp));
  }
}
