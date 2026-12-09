import { Injectable, computed, effect, signal } from '@angular/core';

import { Quest } from './models';

export type FocusPhase = 'setup' | 'running' | 'paused' | 'done';

export interface FocusSession {
  questId: number;
  questTitle: string;
  minutes: number;
  phase: FocusPhase;
  /** When running: the time it ends (epoch ms). */
  endsAt: number | null;
  /** When paused or set up: what is left. */
  remainingMs: number;
}

const STORAGE_KEY = 'next-level.focus';
export const FOCUS_LENGTHS = [15, 25, 45] as const;

/**
 * A focus timer tied to a quest. The end time (not a countdown) is stored,
 * so a refresh or a closed tab never loses or stretches the session.
 */
@Injectable({ providedIn: 'root' })
export class FocusService {
  readonly session = signal<FocusSession | null>(readSession());
  private readonly now = signal(Date.now());
  private timer: ReturnType<typeof setInterval> | undefined;

  readonly remainingMs = computed(() => {
    const s = this.session();
    if (!s) return 0;
    return s.phase === 'running' && s.endsAt ? Math.max(0, s.endsAt - this.now()) : s.remainingMs;
  });

  readonly clock = computed(() => {
    const total = Math.ceil(this.remainingMs() / 1000);
    const minutes = Math.floor(total / 60);
    const seconds = total % 60;
    return `${minutes}:${seconds.toString().padStart(2, '0')}`;
  });

  /** 0 to 1, how much of the session has passed. */
  readonly elapsed = computed(() => {
    const s = this.session();
    return s ? 1 - this.remainingMs() / (s.minutes * 60_000) : 0;
  });

  constructor() {
    effect(() => {
      const s = this.session();
      if (s) localStorage.setItem(STORAGE_KEY, JSON.stringify(s));
      else localStorage.removeItem(STORAGE_KEY);
      this.syncTimer(s?.phase === 'running');
    });

    effect(() => {
      if (this.session()?.phase === 'running' && this.remainingMs() === 0) {
        this.session.update((s) => (s ? { ...s, phase: 'done', endsAt: null, remainingMs: 0 } : s));
      }
    });
  }

  prepare(quest: Quest): void {
    this.session.set({ questId: quest.id, questTitle: quest.title, minutes: 25, phase: 'setup', endsAt: null, remainingMs: 25 * 60_000 });
  }

  start(minutes: number): void {
    this.now.set(Date.now());
    this.session.update((s) => s && { ...s, minutes, phase: 'running', endsAt: Date.now() + minutes * 60_000, remainingMs: minutes * 60_000 });
  }

  pause(): void {
    this.session.update((s) => s && { ...s, phase: 'paused', remainingMs: this.remainingMs(), endsAt: null });
  }

  resume(): void {
    this.now.set(Date.now());
    this.session.update((s) => s && { ...s, phase: 'running', endsAt: Date.now() + s.remainingMs });
  }

  stop(): void {
    this.session.set(null);
  }

  private syncTimer(running: boolean): void {
    if (running && !this.timer) {
      this.timer = setInterval(() => this.now.set(Date.now()), 250);
    } else if (!running && this.timer) {
      clearInterval(this.timer);
      this.timer = undefined;
    }
  }
}

function readSession(): FocusSession | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as FocusSession) : null;
  } catch {
    return null;
  }
}
