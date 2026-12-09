import { signs, skyline } from './backdrop';

describe('backdrop city', () => {
  it('is the same for the same seed and spans the whole strip', () => {
    const a = skyline(42, 70, 150, 140, 470, true);
    expect(skyline(42, 70, 150, 140, 470, true)).toEqual(a);
    const last = a[a.length - 1];
    expect(last.x + last.w).toBeGreaterThanOrEqual(1600);
    expect(a.every((b) => b.h >= 140 && b.h < 470)).toBe(true);
  });

  it('only adds windows when asked', () => {
    expect(skyline(7, 24, 70, 300, 540, false).every((b) => b.windows.length === 0)).toBe(true);
  });

  it('hangs signs only where the whole word fits on the building', () => {
    const city = skyline(42, 70, 150, 140, 470, true);
    const placed = signs(city, 5);
    expect(placed.length).toBeGreaterThan(0);
    for (const s of placed) {
      const host = city.find((b) => s.x >= b.x && s.x < b.x + b.w)!;
      expect(s.y + s.chars.length * 38).toBeLessThanOrEqual(560);
      expect(host.h).toBeGreaterThanOrEqual(220);
    }
  });
});
