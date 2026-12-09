import { goalText } from './trials-page';

describe('goalText', () => {
  it('describes day-based goals', () => {
    expect(goalText({ goal: 'ActiveDays', target: 5, category: 'Mind' })).toBe('5 active days');
  });

  it('names the stat for quest-count goals', () => {
    expect(goalText({ goal: 'Completions', target: 7, category: 'Career' })).toBe('7 Drive quests');
  });

  it('says plain quests when any category counts', () => {
    expect(goalText({ goal: 'Completions', target: 300, category: null })).toBe('300 quests');
  });
});
