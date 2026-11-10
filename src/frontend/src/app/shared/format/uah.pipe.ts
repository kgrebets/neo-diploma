import { Pipe, PipeTransform } from '@angular/core';

const formatter = new Intl.NumberFormat('uk-UA', { maximumFractionDigits: 2 });

/** Formats a price in hryvnias: 1489 → "1 489 ₴" (non-breaking spaces). */
@Pipe({ name: 'uah' })
export class UahPipe implements PipeTransform {
  transform(value: number | null | undefined): string {
    return value === null || value === undefined ? '' : `${formatter.format(value)} ₴`;
  }
}
