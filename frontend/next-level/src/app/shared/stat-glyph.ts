import { Component, input } from '@angular/core';

import { QuestCategory } from '../core/models';

/** One small line icon per stat: Vitality a heart, Intellect a book, Drive a rising arrow, Discipline an hourglass. */
@Component({
  selector: 'app-stat-glyph',
  template: `
    <svg viewBox="0 0 24 24" aria-hidden="true">
      @switch (category()) {
        @case ('Body') { <path d="M12 20s-7.5-4.6-7.5-10.2A4.2 4.2 0 0 1 12 7.3a4.2 4.2 0 0 1 7.5 2.5C19.5 15.4 12 20 12 20Z" /> }
        @case ('Mind') { <path d="M3 6.5c3-1.3 6-1.1 9 .8 3-1.9 6-2.1 9-.8V19c-3-1.3-6-1.1-9 .8-3-1.9-6-2.1-9-.8ZM12 7.3v12.5" /> }
        @case ('Career') { <path d="M4 18.5 10 12.5l3.5 3.5L20 9.5M14.5 9.5H20V15" /> }
        @case ('Discipline') { <path d="M6.5 3.5h11M6.5 20.5h11M8 3.5c0 5 8 4.5 8 8.5s-8 3.5-8 8.5M16 3.5c0 5-8 4.5-8 8.5s8 3.5 8 8.5" /> }
      }
    </svg>
  `,
  styles: `
    :host { display: inline-block; flex: none; width: 1.1em; height: 1.1em; color: var(--glyph-color, currentColor); }
    svg { display: block; width: 100%; height: 100%; }
    path { fill: none; stroke: currentColor; stroke-width: 1.8; stroke-linecap: round; stroke-linejoin: round; }
  `,
})
export class StatGlyph {
  readonly category = input.required<QuestCategory>();
}
