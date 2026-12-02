import { DurationPipe } from './duration.pipe';

describe('DurationPipe', () => {
  const pipe = new DurationPipe();

  it('formats hours and minutes', () => {
    expect(pipe.transform(795)).toBe('13h 15m');
  });

  it('formats minutes under an hour', () => {
    expect(pipe.transform(40)).toBe('40m');
  });
});
