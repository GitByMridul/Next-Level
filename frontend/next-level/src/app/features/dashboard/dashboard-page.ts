import { DecimalPipe } from '@angular/common';
import { Component, DestroyRef, computed, effect, inject, signal, untracked } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Observable, finalize, forkJoin, map } from 'rxjs';

import { ApiService } from '../../core/api.service';
import { CelebrationService } from '../../core/celebration.service';
import { errorMessage } from '../../core/errors';
import { FocusService } from '../../core/focus.service';
import { formatCountdown, msUntilReset } from '../../core/reset-countdown';
import {
  ActiveTrial,
  CompleteResult,
  FREQUENCY_LABELS,
  Ladder,
  PlayerSummary,
  QuestFrequency,
  QuestSuggestion,
  STAT_NAMES,
  TodayQuest,
  TodayResponse,
  WeeklyInsight,
} from '../../core/models';
import { LocalDatePipe } from '../../shared/local-date.pipe';
import { Companion, CompanionMood } from '../../shared/companion';
import { RankBadge } from '../../shared/rank-badge';
import { RankRoad } from '../../shared/rank-road';
import { StatGlyph } from '../../shared/stat-glyph';
import { TickNumber } from '../../shared/tick-number';
import { LadderPanel } from './ladder-panel';
import { ProgressChart } from './progress-chart';
import { SIDE_QUESTS, SideQuest, sideQuestCandidates } from './side-quests';

/** Streak length -> heat step 0..6 (the Kiln ramp): a longer streak burns hotter. */
export function heatStep(days: number): number {
  if (days <= 0) return 0;
  if (days < 3) return 2;
  if (days < 7) return 3;
  if (days < 14) return 4;
  if (days < 30) return 5;
  return 6;
}

interface XpFloat {
  id: number;
  questId: number;
  text: string;
}

/** What Ember says right after a quest is ticked off. */
const CHEERS = [
  'Nice. Keep it rolling.',
  'That counts. On to the next one.',
  'XP in the bank.',
  'Stronger than yesterday.',
  'Small win. Big pattern.',
];

/** Six sparks per burst, evenly around the check button. */
const BURST_ANGLES = [0, 60, 120, 180, 240, 300];

const GROUPS: { frequency: QuestFrequency; title: string; empty: string }[] = [
  { frequency: 'Daily', title: 'Daily quests', empty: 'No daily quests. Add one to start a streak.' },
  { frequency: 'Weekly', title: 'This week', empty: '' },
  { frequency: 'OneOff', title: 'Side tasks', empty: '' },
];

@Component({
  selector: 'app-dashboard-page',
  imports: [RouterLink, DecimalPipe, LocalDatePipe, RankBadge, TickNumber, Companion, StatGlyph, RankRoad, LadderPanel, ProgressChart],
  templateUrl: './dashboard-page.html',
  styleUrl: './dashboard-page.css',
})
export class DashboardPage {
  private readonly api = inject(ApiService);
  private readonly celebration = inject(CelebrationService);
  protected readonly focus = inject(FocusService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);

  protected readonly statNames = STAT_NAMES;
  protected readonly frequencyLabels = FREQUENCY_LABELS;

  protected readonly summary = signal<PlayerSummary | null>(null);
  protected readonly today = signal<TodayResponse | null>(null);
  protected readonly insight = signal<WeeklyInsight | null>(null);
  protected readonly trials = signal<ActiveTrial[]>([]);
  protected readonly ladder = signal<Ladder | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busyIds = signal<ReadonlySet<number>>(new Set());
  protected readonly addingTitles = signal<ReadonlySet<string>>(new Set());
  protected readonly floats = signal<XpFloat[]>([]);
  protected readonly toast = signal<{ text: string; retry?: () => void } | null>(null);
  protected readonly bursts = signal<ReadonlySet<number>>(new Set());
  protected readonly cheer = signal<string | null>(null);
  protected readonly burstAngles = BURST_ANGLES;
  protected readonly sideQuest = signal<SideQuest | null>(null);
  protected readonly takingSide = signal(false);

  protected readonly mood = computed<CompanionMood>(() => {
    const s = this.summary();
    if (this.cheer()) return 'cheer';
    if (this.today()?.dailyClear.cleared) return 'proud';
    if (s?.streak.penaltyActive && !s.streak.completedToday) return 'sleepy';
    return 'idle';
  });

  /** Ember's line: one short, concrete next step (ADHD-friendly: always say what to do next). */
  protected readonly companionLine = computed(() => {
    const s = this.summary();
    const t = this.today();
    if (!s || !t) return '';
    const cheer = this.cheer();
    if (cheer) return cheer;

    const session = this.focus.session();
    if (session?.phase === 'running') return `Focus on “${session.questTitle}”. I’ll keep the fire going.`;
    if (s.streak.penaltyActive && !s.streak.completedToday) return 'We lost the streak yesterday. One quest today and the fire is back.';

    const clear = t.dailyClear;
    if (clear.dailyTotal === 0) return 'No daily quests yet. Add one and we start a streak together.';
    if (clear.cleared) return `Day cleared, ${s.streak.current} ${s.streak.current === 1 ? 'day' : 'days'} in a row. This is how levels are made.`;
    const left = clear.dailyTotal - clear.dailyDone;
    if (clear.dailyDone === 0) return 'New day. Start with the easiest quest; momentum does the rest.';
    return `${left} ${left === 1 ? 'quest' : 'quests'} left for the Daily Clear. +${clear.bonus} XP is waiting.`;
  });

  /** Ticks every 30s so the reset countdown stays current. */
  private readonly now = signal(Date.now());
  private readonly resetMs = computed(() => {
    const zone = this.summary()?.timeZoneId;
    return zone ? msUntilReset(zone, new Date(this.now())) : Infinity;
  });
  protected readonly resetIn = computed(() => formatCountdown(this.resetMs()));
  /** Under an hour left: the countdown turns urgent. */
  protected readonly resetSoon = computed(() => this.resetMs() < 3_600_000);

  /** Stat bars are relative to the strongest stat. */
  protected readonly statMax = computed(() => Math.max(1, ...(this.summary()?.stats.map((st) => st.xp) ?? [])));

  protected readonly xpFraction = computed(() => {
    const s = this.summary();
    return s ? Math.min(1, s.xpIntoLevel / s.xpForNextLevel) : 0;
  });
  protected readonly heat = computed(() => heatStep(this.summary()?.streak.current ?? 0));

  protected readonly groups = computed(() => {
    const quests = this.today()?.quests ?? [];
    return GROUPS.map((group) => ({ ...group, items: quests.filter((q) => q.quest.frequency === group.frequency) }))
      .filter((group) => group.items.length > 0 || group.frequency === 'Daily');
  });

  protected readonly dailyItems = computed(() => this.today()?.quests.filter((q) => q.quest.frequency === 'Daily') ?? []);

  private floatId = 0;
  private toastTimer: ReturnType<typeof setTimeout> | undefined;
  private cheerTimer: ReturnType<typeof setTimeout> | undefined;

  constructor() {
    this.load();
    const clock = setInterval(() => this.now.set(Date.now()), 30_000);
    this.destroyRef.onDestroy(() => {
      clearInterval(clock);
      clearTimeout(this.toastTimer);
      clearTimeout(this.cheerTimer);
    });

    // Progress changed elsewhere (the focus bar completed a quest): re-read from the server.
    let firstRun = true;
    effect(() => {
      this.celebration.progressVersion();
      if (firstRun) {
        firstRun = false;
        return;
      }
      untracked(() => this.refresh());
    });
  }

  load(): void {
    this.loadError.set(null);
    this.fetch().subscribe({
      next: (data) => this.apply(data),
      error: (err: unknown) => this.loadError.set(errorMessage(err, 'Could not load your day.')),
    });
  }

  /** Optimistic: the row flips at once; the server confirms (and pays XP) behind it, or the row flips back. */
  toggle(item: TodayQuest): void {
    const id = item.quest.id;
    if (this.busyIds().has(id)) return;
    const wasDone = item.isDone;

    this.busyIds.update((ids) => new Set(ids).add(id));
    this.setDone(id, !wasDone);
    if (!wasDone) this.celebrateTick(id);

    const request: Observable<CompleteResult | null> = wasDone
      ? this.api.undo(id, item.completedOn).pipe(map(() => null))
      : this.api.complete(id, { amount: item.quest.dailyTarget });

    request
      .pipe(finalize(() => this.busyIds.update((ids) => { const next = new Set(ids); next.delete(id); return next; })))
      .subscribe({
        next: (result) => {
          if (result && result.xpGained > 0) {
            this.addFloat(id, `+${result.xpGained - result.dailyClearBonus} XP`);
            this.celebration.celebrate(result); // also triggers the refresh
          } else {
            this.refresh();
          }
        },
        error: (err: unknown) => {
          this.setDone(id, wasDone);
          this.showToast({ text: errorMessage(err, 'Could not save that.'), retry: () => this.toggle({ ...item }) });
        },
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
        next: () => this.refresh(),
        error: (err: unknown) => this.showToast({ text: errorMessage(err) }),
      });
  }

  /** Show a different side quest, skipping ones already on today's list. */
  rollSideQuest(): void {
    const taken = this.today()?.quests.map((q) => q.quest.title) ?? [];
    const options = sideQuestCandidates(SIDE_QUESTS, taken, this.sideQuest());
    this.sideQuest.set(options.length ? options[Math.floor(Math.random() * options.length)] : null);
  }

  /** Adds the side quest as a one-off: it lands under Side tasks, ready for the focus timer. */
  takeSideQuest(quest: SideQuest): void {
    const { why: _, ...input } = quest;
    this.takingSide.set(true);
    this.api
      .createQuest(input)
      .pipe(finalize(() => this.takingSide.set(false)))
      .subscribe({
        next: () => {
          this.sideQuest.set(null);
          this.refresh();
        },
        error: (err: unknown) => this.showToast({ text: errorMessage(err, 'Could not add the side quest.') }),
      });
  }

  floatsFor(questId: number): XpFloat[] {
    return this.floats().filter((f) => f.questId === questId);
  }

  /** The server is the source of truth: after any change, re-read instead of guessing locally. */
  private refresh(): void {
    this.fetch().subscribe({ next: (data) => this.apply(data) });
  }

  private fetch() {
    return forkJoin({
      summary: this.api.me(),
      today: this.api.today(),
      insight: this.api.weeklyInsight(),
      trials: this.api.trials(),
      ladder: this.api.ladder(),
    });
  }

  private apply(data: { summary: PlayerSummary; today: TodayResponse; insight: WeeklyInsight; trials: { active: ActiveTrial[] }; ladder: Ladder }): void {
    // No contract yet (or an older account): the rule book and contract come first.
    if (!data.summary.contract) {
      void this.router.navigate(['/pact']);
      return;
    }
    this.ladder.set(data.ladder);
    this.summary.set(data.summary);
    this.today.set(data.today);
    this.insight.set(data.insight);
    this.trials.set(data.trials.active);
    if (!this.sideQuest()) this.rollSideQuest();
  }

  private setDone(questId: number, isDone: boolean): void {
    this.today.update((today) => {
      if (!today) return today;
      const quests = today.quests.map((q) => (q.quest.id === questId ? { ...q, isDone, completedOn: isDone ? today.today : null } : q));
      const dailies = quests.filter((q) => q.quest.frequency === 'Daily');
      return { ...today, quests, dailyClear: { ...today.dailyClear, dailyDone: dailies.filter((q) => q.isDone).length } };
    });
  }

  /** Instant feedback on tick: a spark burst on the button and a cheer from Ember. */
  private celebrateTick(questId: number): void {
    this.bursts.update((ids) => new Set(ids).add(questId));
    setTimeout(() => this.bursts.update((ids) => { const next = new Set(ids); next.delete(questId); return next; }), 700);

    this.cheer.set(CHEERS[Math.floor(Math.random() * CHEERS.length)]);
    clearTimeout(this.cheerTimer);
    this.cheerTimer = setTimeout(() => this.cheer.set(null), 2600);
  }

  private addFloat(questId: number, text: string): void {
    const float = { id: ++this.floatId, questId, text };
    this.floats.update((floats) => [...floats, float]);
    setTimeout(() => this.floats.update((floats) => floats.filter((f) => f.id !== float.id)), 1400);
  }

  private showToast(toast: { text: string; retry?: () => void }): void {
    this.toast.set(toast);
    clearTimeout(this.toastTimer);
    if (!toast.retry) this.toastTimer = setTimeout(() => this.toast.set(null), 5000);
  }

  protected retry(): void {
    const retry = this.toast()?.retry;
    this.toast.set(null);
    retry?.();
  }
}
