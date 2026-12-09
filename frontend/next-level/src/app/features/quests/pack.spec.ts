import { Quest } from '../../core/models';
import { HARD_28, missingFromPack } from './quests-page';

describe('missingFromPack', () => {
  const quest = (title: string, isActive = true) => ({ id: 1, title, isActive }) as Quest;

  it('skips quests the player already has, ignoring case', () => {
    const missing = missingFromPack(HARD_28, [quest('run 2 KM'), quest('No soda', false)]);

    expect(missing.map((q) => q.title)).not.toContain('Run 2 km');
    expect(missing.map((q) => q.title)).toContain('No soda');
    expect(missing.length).toBe(7);
  });
});
