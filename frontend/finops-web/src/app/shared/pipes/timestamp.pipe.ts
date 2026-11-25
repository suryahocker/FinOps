import { Pipe, PipeTransform } from '@angular/core';

/** Renders an audit timestamp in the viewer's own time zone, where local time is what matters. */
@Pipe({ name: 'finTimestamp', standalone: true })
export class TimestampPipe implements PipeTransform {
  private static readonly formatter = new Intl.DateTimeFormat('en-US', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });

  transform(value: string | null | undefined): string {
    if (!value) {
      return '-';
    }

    const parsed = Date.parse(value);

    return Number.isNaN(parsed) ? value : TimestampPipe.formatter.format(parsed);
  }
}
