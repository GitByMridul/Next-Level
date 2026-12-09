import { Component, computed, input } from '@angular/core';

import { PlayerRank, RANKS } from '../core/models';

export type CompanionMood = 'idle' | 'cheer' | 'proud' | 'sleepy';

/**
 * Ember, the player's companion: an original flame spirit drawn in SVG.
 * It grows with the rank (D and C add side flames, B a halo, A orbiting sparks, S white heat)
 * and its face follows the day: idle, cheering after a quest, proud when the day is cleared, sleepy after a missed day.
 * Pure presentation: the parent decides the mood. Animations are CSS transforms only.
 */
@Component({
  selector: 'app-companion',
  templateUrl: './companion.html',
  styleUrl: './companion.css',
  host: {
    class: 'companion',
    '[attr.data-rank]': 'rank()',
    '[attr.data-mood]': 'mood()',
    '[style.--size]': 'size() + "px"',
  },
})
export class Companion {
  readonly rank = input<PlayerRank>('E');
  readonly mood = input<CompanionMood>('idle');
  readonly size = input(120);

  /** 0 for E up to 5 for S. */
  protected readonly tier = computed(() => RANKS.indexOf(this.rank()));
  protected readonly sparks = computed(() => (this.tier() >= 5 ? [0, 90, 180, 270] : this.tier() >= 4 ? [0, 180] : []));
}
