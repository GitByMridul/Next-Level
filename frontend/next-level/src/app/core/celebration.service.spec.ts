import { TestBed } from '@angular/core/testing';

import { CelebrationService } from './celebration.service';

describe('CelebrationService', () => {
  let service: CelebrationService;
  const base = { xpGained: 40, level: 3, leveledUp: false, rank: 'E' as const, rankedUp: false };

  beforeEach(() => {
    service = TestBed.inject(CelebrationService);
  });

  it('queues nothing for a plain completion, but still signals a progress change', () => {
    service.celebrate(base);

    expect(service.current()).toBeNull();
    expect(service.progressVersion()).toBe(1);
  });

  it('shows the day clear first, then the level, one at a time', () => {
    service.celebrate({ ...base, leveledUp: true, dailyClearBonus: 36 });

    expect(service.current()?.kind).toBe('clear');
    expect(service.current()?.figure).toBe('+36');
    service.dismiss();
    expect(service.current()?.kind).toBe('level');
    service.dismiss();
    expect(service.current()).toBeNull();
  });

  it('a rank up replaces the level moment', () => {
    service.celebrate({ ...base, level: 5, leveledUp: true, rank: 'D', rankedUp: true });

    expect(service.current()?.kind).toBe('rank');
    expect(service.current()?.headline).toBe('Rank D reached');
    service.dismiss();
    expect(service.current()).toBeNull();
  });

  it('names a cleared trial', () => {
    service.celebrate({ ...base, xpGained: 120 }, 'Five days of focus');

    expect(service.current()?.headline).toBe('Five days of focus, cleared');
    expect(service.current()?.figure).toBe('+120');
  });
});
