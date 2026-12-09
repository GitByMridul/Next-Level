import { Component, ElementRef, effect, input, viewChild } from '@angular/core';

import { Ladder } from '../../core/models';

/** The rivals by division, with the player's own row highlighted. Presentational: data in, nothing out. */
@Component({
  selector: 'app-ladder-panel',
  template: `
    @let l = ladder();
    <header class="ladder__head">
      <h2 id="ladder-title">Ladder</h2>
      <p class="ladder__you"><span class="figure">#{{ l.position }}</span> of {{ l.total }} · {{ l.division }}</p>
      <p class="ladder__power">
        <span class="figure">{{ l.rating }}</span> power
        @if (l.lastDayChange !== 0) {
          <span class="ladder__change" [class.is-down]="l.lastDayChange < 0">{{ l.lastDayChange > 0 ? '+' : '' }}{{ l.lastDayChange }} yesterday</span>
        }
      </p>
    </header>
    <div class="ladder__scroll" #scroller>
      @for (division of l.divisions; track division.name) {
        <section class="ladder__division" [attr.aria-label]="division.name + ' division'">
          <h3>{{ division.name }} <span>{{ division.minRating }}+</span></h3>
          <ol role="list">
            @for (entry of division.entries; track entry.position) {
              <li [class.is-you]="entry.isYou" [attr.aria-current]="entry.isYou ? 'true' : null">
                <span class="ladder__pos">{{ entry.position }}</span>
                <span class="ladder__name">
                  {{ entry.name }}
                  <small>{{ entry.isYou ? 'You' : entry.title }}</small>
                </span>
                <span class="ladder__rating">{{ entry.rating }}</span>
              </li>
            }
          </ol>
        </section>
      }
    </div>
  `,
  styleUrl: './ladder-panel.css',
  host: { 'aria-labelledby': 'ladder-title', role: 'complementary' },
})
export class LadderPanel {
  readonly ladder = input.required<Ladder>();
  private readonly scroller = viewChild.required<ElementRef<HTMLElement>>('scroller');

  constructor() {
    // Keep the player's row in view inside the panel (not scrollIntoView: that would scroll the page too).
    effect(() => {
      this.ladder();
      const box = this.scroller().nativeElement;
      setTimeout(() => {
        const you = box.querySelector<HTMLElement>('.is-you');
        if (you) box.scrollTop = you.offsetTop - box.clientHeight / 2;
      });
    });
  }
}
