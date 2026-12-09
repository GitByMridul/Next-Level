import { roadProgress } from './rank-road';

describe('roadProgress', () => {
  it('starts at 0, ends at 1', () => {
    expect(roadProgress(1)).toBe(0);
    expect(roadProgress(45)).toBe(1);
    expect(roadProgress(80)).toBe(1);
  });

  it('counts whole ranks plus the share of the current one', () => {
    expect(roadProgress(5)).toBeCloseTo(1 / 5); // rank D starts
    expect(roadProgress(7)).toBeCloseTo((1 + 2 / 5) / 5); // 2 of D's 5 levels
    expect(roadProgress(15)).toBeCloseTo((2 + 5 / 10) / 5); // halfway through C
  });
});
