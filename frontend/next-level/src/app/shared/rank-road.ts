import { Component, computed, input } from '@angular/core';

import { PlayerRank, RANK_MIN_LEVELS, RANKS } from '../core/models';
import { RankBadge } from './rank-badge';

/** Position along the E-to-S road, 0..1: whole ranks passed plus the share of the current rank's levels. */
export function roadProgress(level: number): number {
  const last = RANKS.length - 1;
  let i = 0;
  while (i < last && level >= RANK_MIN_LEVELS[i + 1]) i++;
  if (i >= last) return 1;
  const span = RANK_MIN_LEVELS[i + 1] - RANK_MIN_LEVELS[i];
  return (i + (level - RANK_MIN_LEVELS[i]) / span) / last;
}

/** The road from rank E to S: emblems on a line that draws itself up to where the player stands. */
@Component({
  selector: 'app-rank-road',
  imports: [RankBadge],
  template: `
    <div class="road__track" aria-hidden="true">
      <span class="road__fill" [style.--p]="progress()"></span>
    </div>
    <ol class="road__stops">
      @for (stop of stops(); track stop.rank) {
        <li class="road__stop" [class.is-current]="stop.rank === rank()" [class.is-ahead]="stop.ahead">
          <app-rank-badge [rank]="stop.rank" size="small" [dim]="stop.ahead" />
          <span class="road__level">
            @if (stop.rank === rank()) { You, level {{ level() }} } @else { Level {{ stop.min }} }
          </span>
        </li>
      }
    </ol>
  `,
  styles: `
    :host { position: relative; display: block; padding-top: var(--space-xs); }
    .road__track {
      position: absolute; top: calc(var(--space-xs) + 17px); left: 8.33%; right: 8.33%; height: 2px;
      background: var(--color-paper-3); border-radius: var(--radius-pill); overflow: clip;
    }
    /* The line draws itself on arrival (transform only). */
    .road__fill {
      display: block; height: 100%; background: linear-gradient(to right, var(--heat-2), var(--heat-4));
      transform-origin: left center; transform: scaleX(var(--p));
      animation: road-draw 1.4s var(--ease-out) 300ms both;
    }
    .road__stops { position: relative; display: grid; grid-template-columns: repeat(6, minmax(0, 1fr)); margin: 0; padding: 0; list-style: none; }
    .road__stop { display: grid; justify-items: center; gap: var(--space-2xs); text-align: center; }
    .road__level { color: var(--color-muted); font-size: var(--text-xs); }
    .road__stop.is-current .road__level { color: var(--color-ink); font-weight: 500; }
    .road__stop.is-current app-rank-badge { position: relative; }
    /* The current rank breathes: a ring pulses out from it. */
    .road__stop.is-current app-rank-badge::after {
      content: ''; position: absolute; inset: -6px; border-radius: 50%;
      box-shadow: 0 0 0 2px var(--color-accent); opacity: 0;
      animation: soft-pulse 2.4s var(--ease-out) infinite;
    }
    @keyframes road-draw { from { transform: scaleX(0); } }
    @keyframes soft-pulse { 0% { opacity: 0.8; transform: scale(0.85); } 100% { opacity: 0; transform: scale(1.5); } }
    @media (prefers-reduced-motion: reduce) { .road__fill, .road__stop app-rank-badge::after { animation: none !important; } }
  `,
})
export class RankRoad {
  readonly rank = input.required<PlayerRank>();
  readonly level = input.required<number>();

  protected readonly progress = computed(() => roadProgress(this.level()));
  protected readonly stops = computed(() => {
    const current = RANKS.indexOf(this.rank());
    return RANKS.map((rank, i) => ({ rank, min: RANK_MIN_LEVELS[i], ahead: i > current }));
  });
}
