/**
 * The two conversions the booking form needs. They live in their own file so
 * they can be tested without a browser or a component.
 */

/** `2027-01-20T09:00` (a local wall-clock time) -> the same instant as ISO 8601 in UTC. */
export function toUtcIso(localValue: string): string {
  if (!localValue) {
    return '';
  }

  return new Date(localValue).toISOString();
}

/** A Date as the value a datetime-local input expects, in the browser's timezone. */
export function toLocalInput(date: Date): string {
  const pad = (value: number): string => value.toString().padStart(2, '0');

  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}
