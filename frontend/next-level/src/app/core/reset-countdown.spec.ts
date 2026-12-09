import { formatCountdown, msUntilReset } from './reset-countdown';

describe('reset countdown', () => {
  it('counts to midnight in the player time zone, not UTC', () => {
    // 13:00 UTC is 18:30 in Kolkata: 5h 30m to go there, 11h in UTC.
    const now = new Date('2026-12-09T13:00:00Z');
    expect(msUntilReset('Asia/Kolkata', now)).toBe(5.5 * 3_600_000);
    expect(msUntilReset('UTC', now)).toBe(11 * 3_600_000);
  });

  it('is a full day right at local midnight', () => {
    expect(msUntilReset('Asia/Kolkata', new Date('2026-12-09T18:30:00Z'))).toBe(86_400_000);
  });

  it('formats hours and minutes', () => {
    expect(formatCountdown(5.5 * 3_600_000)).toBe('5h 30m');
    expect(formatCountdown(12 * 60_000)).toBe('12m');
    expect(formatCountdown(-5)).toBe('0m');
  });
});
