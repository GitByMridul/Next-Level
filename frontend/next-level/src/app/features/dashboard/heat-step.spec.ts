import { heatStep } from './dashboard-page';

describe('heatStep', () => {
  it.each([
    [0, 0],
    [1, 2],
    [3, 3],
    [7, 4],
    [14, 5],
    [30, 6],
    [365, 6],
  ])('streak of %i days -> heat step %i', (days, step) => {
    expect(heatStep(days)).toBe(step);
  });
});
