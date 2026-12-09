import { TestBed } from '@angular/core/testing';

import { FocusService } from './focus.service';
import { Quest } from './models';

describe('FocusService', () => {
  const quest: Quest = { id: 7, title: 'Study block', category: 'Mind', xpReward: 40, frequency: 'Daily', dailyTarget: null, isActive: true };

  beforeEach(() => {
    localStorage.clear();
    vi.useFakeTimers();
  });

  afterEach(() => vi.useRealTimers());

  it('counts down from the chosen length', () => {
    const focus = TestBed.inject(FocusService);
    focus.prepare(quest);
    focus.start(15);

    vi.advanceTimersByTime(60_000);
    TestBed.tick();

    expect(focus.clock()).toBe('14:00');
    expect(focus.session()?.phase).toBe('running');
  });

  it('pausing freezes the clock', () => {
    const focus = TestBed.inject(FocusService);
    focus.prepare(quest);
    focus.start(25);
    vi.advanceTimersByTime(5 * 60_000);
    focus.pause();

    vi.advanceTimersByTime(10 * 60_000);
    TestBed.tick();

    expect(focus.clock()).toBe('20:00');
  });

  it('ends in the done phase', () => {
    const focus = TestBed.inject(FocusService);
    focus.prepare(quest);
    focus.start(15);

    vi.advanceTimersByTime(15 * 60_000 + 500);
    TestBed.tick();

    expect(focus.session()?.phase).toBe('done');
  });

  it('survives a reload (the session is stored with its end time)', () => {
    const focus = TestBed.inject(FocusService);
    focus.prepare(quest);
    focus.start(25);
    TestBed.tick();

    const stored = JSON.parse(localStorage.getItem('next-level.focus')!);

    expect(stored.questId).toBe(7);
    expect(stored.endsAt).toBeGreaterThan(Date.now());
  });
});
