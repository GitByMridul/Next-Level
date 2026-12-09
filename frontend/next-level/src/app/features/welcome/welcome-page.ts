import { Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';

import { ApiService } from '../../core/api.service';
import { errorMessage } from '../../core/errors';
import { CATEGORIES, GoalOption, GoalStep, OnboardingInput, Pace, QuestCategory, STAT_NAMES } from '../../core/models';
import { StatGlyph } from '../../shared/stat-glyph';

/** What each area means in plain words, shown on the first question. */
const AREA_HINTS: Record<QuestCategory, string> = {
  Body: 'Workouts, steps, water, sleep',
  Mind: 'Study, reading, coding, journaling',
  Career: 'Applications, portfolio, interviews',
  Discipline: 'Bedtime, screen time, budgeting',
};

export const PACES: readonly { value: Pace; label: string; hint: string }[] = [
  { value: 'Gentle', label: 'Gentle', hint: 'Small wins every day. Best if you are starting from zero.' },
  { value: 'Steady', label: 'Steady', hint: 'A real stretch you can still do on a busy day.' },
  { value: 'Push', label: 'Push', hint: 'Hard mode. For habits you already keep.' },
];

/** The step a goal shows at the chosen pace: "Run 1 km" when gentle, "Run 5 km" when pushing. */
export function stepFor(goal: GoalOption, pace: Pace): GoalStep {
  return pace === 'Gentle' ? goal.gentle : pace === 'Push' ? goal.push : goal.steady;
}

const LAST_STEP = 3;

/**
 * The welcome questionnaire, shown once after sign-up: areas, pace, daily quests, big goal.
 * All state is local signals until the end; one POST turns the answers into quests on the server.
 */
@Component({
  selector: 'app-welcome-page',
  imports: [StatGlyph],
  templateUrl: './welcome-page.html',
  styleUrl: './welcome-page.css',
})
export class WelcomePage {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  protected readonly categories = CATEGORIES;
  protected readonly statNames = STAT_NAMES;
  protected readonly areaHints = AREA_HINTS;
  protected readonly paces = PACES;
  protected readonly stepFor = stepFor;
  protected readonly lastStep = LAST_STEP;

  protected readonly step = signal(0);
  protected readonly areas = signal<ReadonlySet<QuestCategory>>(new Set());
  protected readonly pace = signal<Pace>('Steady');
  protected readonly picked = signal<ReadonlySet<string>>(new Set());
  protected readonly mainGoal = signal('');

  protected readonly catalog = signal<GoalOption[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);

  /** Goals for the chosen areas, grouped so the list reads area by area. */
  protected readonly goalGroups = computed(() =>
    this.categories
      .filter((c) => this.areas().has(c))
      .map((category) => ({ category, goals: (this.catalog() ?? []).filter((g) => g.category === category) })),
  );

  /** Picked goals that are still in a chosen area (un-ticking an area drops its goals). */
  protected readonly chosenKeys = computed(() =>
    (this.catalog() ?? []).filter((g) => this.areas().has(g.category) && this.picked().has(g.key)).map((g) => g.key),
  );

  protected readonly canContinue = computed(() => {
    switch (this.step()) {
      case 0: return this.areas().size > 0;
      case 2: return this.chosenKeys().length > 0;
      default: return true;
    }
  });

  constructor() {
    this.api.onboardingGoals().subscribe({
      next: (response) => this.catalog.set(response.goals),
      error: (err: unknown) => this.loadError.set(errorMessage(err, 'Could not load the questions.')),
    });
  }

  toggleArea(category: QuestCategory): void {
    this.areas.update((set) => toggled(set, category));
  }

  toggleGoal(key: string): void {
    this.picked.update((set) => toggled(set, key));
  }

  back(): void {
    this.goTo(this.step() - 1);
  }

  next(): void {
    if (!this.canContinue()) return;
    if (this.step() === LAST_STEP) {
      this.finish({ goals: this.chosenKeys(), pace: this.pace(), mainGoal: this.mainGoal().trim() || null });
    } else {
      this.goTo(this.step() + 1);
    }
  }

  /** Skipping keeps the four starter quests the server created at sign-up. */
  skip(): void {
    this.finish({ goals: [], pace: 'Steady', mainGoal: null });
  }

  private goTo(step: number): void {
    this.step.set(step);
    this.error.set(null);
    // Move focus to the new question so screen readers announce it (setTimeout: after Angular renders).
    setTimeout(() => document.getElementById('welcome-title')?.focus());
  }

  private finish(input: OnboardingInput): void {
    this.submitting.set(true);
    this.error.set(null);
    this.api.completeOnboarding(input).subscribe({
      next: () => void this.router.navigate(['/pact']),
      error: (err: unknown) => {
        // 409: already onboarded (e.g. a second tab). Nothing to save, just go to the app.
        if ((err as { status?: number }).status === 409) {
          void this.router.navigate(['/pact']);
          return;
        }
        this.error.set(errorMessage(err, 'Could not save your answers. Try again.'));
        this.submitting.set(false);
      },
    });
  }
}

function toggled<T>(set: ReadonlySet<T>, value: T): ReadonlySet<T> {
  const copy = new Set(set);
  if (!copy.delete(value)) copy.add(value);
  return copy;
}
