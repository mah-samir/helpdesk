import { TestBed } from '@angular/core/testing';
import { fakeLanguage } from '../../testing/fakes';
import { RelativeTimePipe } from './relative-time.pipe';

describe('RelativeTimePipe', () => {
  const now = new Date('2026-12-11T12:00:00Z');

  function pipe(lang: 'en' | 'ar' = 'en') {
    TestBed.configureTestingModule({ providers: [RelativeTimePipe, fakeLanguage(lang)] });
    return TestBed.inject(RelativeTimePipe);
  }

  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(now);
  });
  afterEach(() => vi.useRealTimers());

  it('shows future deadlines in the largest whole unit', () => {
    expect(pipe().transform(new Date(now.getTime() + 20 * 60_000))).toBe('in 20 minutes');
  });

  it('shows past times', () => {
    expect(pipe().transform(new Date(now.getTime() - 3 * 3_600_000))).toBe('3 hours ago');
  });

  it('treats less than a minute as now', () => {
    expect(pipe().transform(new Date(now.getTime() + 10_000))).toBe('this minute');
  });

  it('formats in Arabic when Arabic is selected', () => {
    expect(pipe('ar').transform(new Date(now.getTime() - 2 * 86_400_000))).toBe(
      new Intl.RelativeTimeFormat('ar', { numeric: 'auto' }).format(-2, 'day'),
    );
  });

  it('returns an empty string for a missing date', () => {
    expect(pipe().transform(null)).toBe('');
  });
});
