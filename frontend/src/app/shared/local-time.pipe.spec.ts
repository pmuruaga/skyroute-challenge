import { LocalTimePipe } from './local-time.pipe';

describe('LocalTimePipe', () => {
  const pipe = new LocalTimePipe();

  it('keeps the local time of a negative offset', () => {
    expect(pipe.transform('2027-01-15T22:30:00-03:00')).toBe('22:30');
  });

  it('keeps the local time of a positive offset', () => {
    expect(pipe.transform('2027-01-16T15:45:00+01:00')).toBe('15:45');
  });
});
