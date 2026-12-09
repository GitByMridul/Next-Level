import { bucketLabel } from './progress-chart';
import { SIDE_QUESTS, sideQuestCandidates } from './side-quests';

describe('sideQuestCandidates', () => {
  it('skips quests already on today’s list (any case) and the one showing now', () => {
    const [first, second] = SIDE_QUESTS;
    const candidates = sideQuestCandidates(SIDE_QUESTS, [first.title.toUpperCase()], second);

    expect(candidates).not.toContain(first);
    expect(candidates).not.toContain(second);
    expect(candidates.length).toBe(SIDE_QUESTS.length - 2);
  });
});

describe('bucketLabel', () => {
  it('labels days, sparse month days and months', () => {
    expect(bucketLabel('Week', '2026-12-07')).toBe('Mon');
    expect(bucketLabel('Month', '2026-12-05')).toBe('5');
    expect(bucketLabel('Month', '2026-12-06')).toBe('');
    expect(bucketLabel('Overall', '2027-01-01')).toBe('Jan 27');
  });
});
