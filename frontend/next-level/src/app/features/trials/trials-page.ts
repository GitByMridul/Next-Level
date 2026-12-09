import { Component, computed, inject, signal } from '@angular/core';
import { Observable, finalize } from 'rxjs';

import { ApiService } from '../../core/api.service';
import { CelebrationService } from '../../core/celebration.service';
import { errorMessage } from '../../core/errors';
import { ActiveTrial, PlayerRank, RANKS, STAT_NAMES, TrialBoard, TrialCard } from '../../core/models';
import { LocalDatePipe } from '../../shared/local-date.pipe';
import { RankBadge } from '../../shared/rank-badge';

/** "5 of 7 days" style goal text, shared by the library and the running list. */
export function goalText(trial: Pick<TrialCard, 'goal' | 'target' | 'category'> & { durationDays?: number }): string {
  const area = trial.category ? `${STAT_NAMES[trial.category]} ` : '';
  return trial.goal === 'ActiveDays'
    ? `${trial.target} active days`
    : `${trial.target} ${area}quests`;
}

@Component({
  selector: 'app-trials-page',
  imports: [RankBadge, LocalDatePipe],
  templateUrl: './trials-page.html',
  styleUrl: './trials-page.css',
})
export class TrialsPage {
  private readonly api = inject(ApiService);
  private readonly celebration = inject(CelebrationService);

  protected readonly board = signal<TrialBoard | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal<ReadonlySet<string>>(new Set());
  protected readonly message = signal<string | null>(null);
  protected readonly goalText = goalText;

  protected readonly tiers = computed(() => {
    const board = this.board();
    if (!board) return [];
    return RANKS.map((rank) => ({ rank, trials: board.library.filter((t) => t.rank === rank) }))
      .filter((tier) => tier.trials.length > 0);
  });

  protected readonly slotsLeft = computed(() => {
    const board = this.board();
    return board ? board.maxActive - board.active.filter((t) => t.status !== 'Failed').length : 0;
  });

  constructor() {
    this.load();
  }

  load(): void {
    this.loadError.set(null);
    this.api.trials().subscribe({
      next: (board) => this.board.set(board),
      error: (err: unknown) => this.loadError.set(errorMessage(err, 'Could not load trials.')),
    });
  }

  start(trial: TrialCard): void {
    this.run(trial.key, this.api.startTrial(trial.key), () => this.message.set(`${trial.title} started. It runs ${trial.durationDays} days from today.`));
  }

  claim(trial: ActiveTrial): void {
    this.run(`claim-${trial.id}`, this.api.claimTrial(trial.id), (result) => {
      if (result) this.celebration.celebrate(result, trial.title);
    });
  }

  drop(trial: ActiveTrial): void {
    this.run(`drop-${trial.id}`, this.api.dropTrial(trial.id), () => this.message.set(`${trial.title} dropped. Nothing was taken away.`));
  }

  /** Trials open one rank early: a B-rank trial opens at rank C. */
  unlockRank(rank: PlayerRank): PlayerRank {
    return RANKS[Math.max(0, RANKS.indexOf(rank) - 1)];
  }

  isBusy(key: string): boolean {
    return this.busy().has(key);
  }

  private run<T>(key: string, request: Observable<T>, onSuccess: (result: T) => void): void {
    this.busy.update((b) => new Set(b).add(key));
    this.message.set(null);
    request
      .pipe(finalize(() => this.busy.update((b) => { const next = new Set(b); next.delete(key); return next; })))
      .subscribe({
        next: (result) => {
          onSuccess(result);
          this.load();
        },
        error: (err: unknown) => this.message.set(errorMessage(err)),
      });
  }
}
