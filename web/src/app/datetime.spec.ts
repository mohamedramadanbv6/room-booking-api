import { toLocalInput, toUtcIso } from './datetime';

describe('toUtcIso', () => {
  it('turns a local wall-clock time into the same instant in UTC', () => {
    // Built from local parts on purpose, so the expectation is right in any timezone.
    const expected = new Date(2027, 0, 20, 9, 0).toISOString();

    expect(toUtcIso('2027-01-20T09:00')).toBe(expected);
  });

  it('returns an empty string when the field is empty, so the API reports the field', () => {
    expect(toUtcIso('')).toBe('');
  });
});

describe('toLocalInput', () => {
  it('formats a Date the way a datetime-local input expects', () => {
    expect(toLocalInput(new Date(2027, 0, 20, 9, 5))).toBe('2027-01-20T09:05');
  });

  it('round-trips back to the same instant', () => {
    const date = new Date(2027, 0, 20, 9, 5);

    expect(toUtcIso(toLocalInput(date))).toBe(date.toISOString());
  });
});
