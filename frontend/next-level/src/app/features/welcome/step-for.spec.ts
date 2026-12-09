import { GoalOption } from '../../core/models';
import { stepFor } from './welcome-page';

describe('stepFor', () => {
  const run: GoalOption = {
    key: 'run', category: 'Body', xpReward: 40,
    gentle: { title: 'Run 1 km', target: null },
    steady: { title: 'Run 2 km', target: null },
    push: { title: 'Run 5 km', target: null },
  };

  it('shows the step for the chosen pace', () => {
    expect(stepFor(run, 'Gentle').title).toBe('Run 1 km');
    expect(stepFor(run, 'Steady').title).toBe('Run 2 km');
    expect(stepFor(run, 'Push').title).toBe('Run 5 km');
  });
});
