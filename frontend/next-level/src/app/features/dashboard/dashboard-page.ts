import { DecimalPipe } from '@angular/common';
import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Observable, finalize, forkJoin } from 'rxjs';

import { ApiService } from '../../core/api.service';
import { errorMessage } from '../../core/errors';
import {
  CompleteResult,
  FREQUENCY_LABELS,
  PlayerSummary,
  QuestSuggestion,
  STAT_NAMES,
  TodayQuest,
  TodayResponse,
  WeeklyInsight,
} from '../../core/models';
import { LocalDatePipe } from '../../shared/local-date.pipe';

/** Streak length -> heat step 0..6 (the Kiln ramp): a longer streak burns hotter. */
export function heatStep(days: number): number {
  if (days <= 0) return 0;
  if (days < 3) return 2;
  if (days < 7) return 3;
  if (days < 14) return 4;
  if (days < 30) return 5;
  return 6;
}

@Component({
  selector: 'app-dashboard-page',
  imports: [RouterLink, DecimalPipe, LocalDatePipe],
  templateUrl: './dashboard-page.html',
  styleUrl: './dashboard-page.css',
})
export class DashboardPage {
  private readonly api = inject(ApiService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly statNames = STAT_NAMES;
  protected readonly frequencyLabels = FREQUENCY_LABELS;

  protected readonly summary = signal<PlayerSummary | null>(null);
  protected readonly today = signal<TodayResponse | null>(null);
  protected readonly insight = signal<WeeklyInsight | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busyIds = signal<ReadonlySet<number>>(new Set());
  protected readonly addingTitles = signal<ReadonlySet<string>>(new Set());
  protected readonly toast = signal<string | null>(null);

  protected readonly xpFraction = computed(() => {
    const s = this.summary();
    return s ? Math.min(1, s.xpIntoLevel / s.xpForNextLevel) : 0;
  });
  protected readonly heat = computed(() => heatStep(this.summary()?.streak.current ?? 0));
  protected readonly doneCount = computed(() => this.today()?.quests.filter((q) => q.isDone).length ?? 0);

  private toastTimer: ReturnType<typeof setTimeout> | undefined;

  constructor() {
    this.load();
    this.destroyRef.onDestroy(() => clearTimeout(this.toastTimer));
  }

  load(): void {
    this.loadError.set(null);
    forkJoin({ summary: this.api.me(), today: this.api.today(), insight: this.api.weeklyInsight() }).subscribe({
      next: ({ summary, today, insight }) => {
        this.summary.set(summary);
        this.today.set(today);
        this.insight.set(insight);
      },
      error: (err: unknown) => this.loadError.set(errorMessage(err, 'Could not load your day.')),
    });
  }

  toggle(item: TodayQuest): void {
    const id = item.quest.id;
    if (this.busyIds().has(id)) return;
    this.busyIds.update((ids) => new Set(ids).add(id));

    const request: Observable<CompleteResult | void> = item.isDone
      ? this.api.undo(id, item.completedOn)
      : this.api.complete(id, { amount: item.quest.dailyTarget });

    request
      .pipe(finalize(() => this.busyIds.update((ids) => { const next = new Set(ids); next.delete(id); return next; })))
      .subscribe({
        next: (result) => {
          if (result && result.leveledUp) {
            this.showToast(`Level ${result.level} reached.`);
          } else if (result && result.xpGained > 0) {
            this.showToast(`+${result.xpGained} XP for ${item.quest.title}.`);
          } else if (!result) {
            this.showToast(`Undid ${item.quest.title}.`);
          }
          this.refresh();
        },
        error: (err: unknown) => this.showToast(errorMessage(err)),
      });
  }

  addSuggestion(suggestion: QuestSuggestion): void {
    this.addingTitles.update((titles) => new Set(titles).add(suggestion.title));
    this.api
      .createQuest({
        title: suggestion.title,
        category: suggestion.category,
        frequency: suggestion.frequency,
        xpReward: suggestion.xpReward,
        dailyTarget: suggestion.dailyTarget,
      })
      .pipe(finalize(() => this.addingTitles.update((titles) => { const next = new Set(titles); next.delete(suggestion.title); return next; })))
      .subscribe({
        next: () => {
          this.showToast(`Added ${suggestion.title} to your quests.`);
          this.refresh();
        },
        error: (err: unknown) => this.showToast(errorMessage(err)),
      });
  }

  /** The server is the source of truth: after any change, re-read instead of guessing locally. */
  private refresh(): void {
    forkJoin({ summary: this.api.me(), today: this.api.today(), insight: this.api.weeklyInsight() }).subscribe({
      next: ({ summary, today, insight }) => {
        this.summary.set(summary);
        this.today.set(today);
        this.insight.set(insight);
      },
    });
  }

  private showToast(message: string): void {
    this.toast.set(message);
    clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => this.toast.set(null), 4000);
  }
}
