import { Injectable, computed, signal } from '@angular/core';

import { PlayerRank } from './models';

/** A big moment worth stopping for: shown one at a time in a dialog. */
export interface Moment {
  kind: 'level' | 'rank' | 'clear' | 'trial';
  figure: string;
  headline: string;
  detail: string;
  /** The player's rank after this moment (Ember is drawn at this rank). */
  rank: PlayerRank;
}

interface ProgressResult {
  xpGained: number;
  level: number;
  leveledUp: boolean;
  rank: PlayerRank;
  rankedUp: boolean;
  dailyClearBonus?: number;
}

/** Queue of celebration moments (level up, rank up, day cleared, trial cleared). */
@Injectable({ providedIn: 'root' })
export class CelebrationService {
  private readonly queue = signal<Moment[]>([]);

  readonly current = computed(() => this.queue()[0] ?? null);

  /** Bumped after any change to progress, so open screens can re-read from the server. */
  readonly progressVersion = signal(0);

  dismiss(): void {
    this.queue.update((moments) => moments.slice(1));
  }

  /** Turns an API result into moments: day clear first, then the level, then the rank (the biggest last). */
  celebrate(result: ProgressResult, trialTitle?: string): void {
    const moments: Moment[] = [];

    if (trialTitle) {
      moments.push({
        kind: 'trial',
        figure: `+${result.xpGained}`,
        headline: `${trialTitle}, cleared`,
        detail: 'Trial reward added to your XP.',
        rank: result.rank,
      });
    }

    if (result.dailyClearBonus && result.dailyClearBonus > 0) {
      moments.push({
        kind: 'clear',
        figure: `+${result.dailyClearBonus}`,
        headline: 'Day cleared',
        detail: 'Every daily quest done today. Bonus XP added.',
        rank: result.rank,
      });
    }

    if (result.rankedUp) {
      moments.push({
        kind: 'rank',
        figure: result.rank,
        rank: result.rank,
        headline: `Rank ${result.rank} reached`,
        detail: `Level ${result.level}. New trials are open.`,
      });
    } else if (result.leveledUp) {
      moments.push({
        kind: 'level',
        figure: String(result.level),
        headline: `Level ${result.level}`,
        detail: 'Every level is a day you showed up.',
        rank: result.rank,
      });
    }

    this.queue.update((queue) => [...queue, ...moments]);
    this.progressVersion.update((v) => v + 1);
  }
}
