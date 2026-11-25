import { Pipe, PipeTransform } from '@angular/core';

/**
 * Money formatting for the whole application: two decimals, thousands separators, and negatives
 * in accounting parentheses.
 */
@Pipe({ name: 'finMoney', standalone: true })
export class MoneyPipe implements PipeTransform {
  private static readonly formatter = new Intl.NumberFormat('en-US', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });

  transform(value: number | null | undefined, options?: { blankWhenZero?: boolean }): string {
    if (value === null || value === undefined) {
      return '-';
    }

    if (options?.blankWhenZero && value === 0) {
      return '';
    }

    const formatted = MoneyPipe.formatter.format(Math.abs(value));

    return value < 0 ? `(${formatted})` : formatted;
  }
}
