import { Component, input } from '@angular/core';

import { PlayerRank } from '../core/models';

/**
 * Rank emblem: an original SVG crest per rank. Each rank adds detail, so progress is visible at a glance:
 * E a plain ring, D a shield, C a double-lined crest, B a winged hexagon, A an eight-point star, S a sun crown.
 * The colour comes from the Kiln heat ramp (E embers, S white heat).
 */
@Component({
  selector: 'app-rank-badge',
  templateUrl: './rank-badge.html',
  styleUrl: './rank-badge.css',
  host: {
    class: 'rank-badge',
    '[attr.data-rank]': 'rank()',
    '[class.rank-badge--large]': 'size() === "large"',
    '[class.rank-badge--small]': 'size() === "small"',
    '[class.is-dim]': 'dim()',
  },
})
export class RankBadge {
  readonly rank = input.required<PlayerRank>();
  readonly size = input<'small' | 'medium' | 'large'>('medium');
  readonly dim = input(false);

  /** Twelve ray angles for the S emblem. */
  protected readonly rays = Array.from({ length: 12 }, (_, i) => i * 30);
}
