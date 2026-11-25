import { Pipe, PipeTransform } from '@angular/core';

/**
 * Renders the API's yyyy-MM-dd accounting dates without touching the time zone: an invoice dated
 * the 31st must not shift period because of the browser's offset.
 */
@Pipe({ name: 'finDate', standalone: true })
export class AccountingDatePipe implements PipeTransform {
  private static readonly formatter = new Intl.DateTimeFormat('en-US', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    timeZone: 'UTC',
  });

  transform(value: string | null | undefined): string {
    if (!value) {
      return '-';
    }

    const isoDate = value.length > 10 ? value.slice(0, 10) : value;
    const parsed = Date.parse(`${isoDate}T00:00:00Z`);

    return Number.isNaN(parsed) ? value : AccountingDatePipe.formatter.format(parsed);
  }
}
