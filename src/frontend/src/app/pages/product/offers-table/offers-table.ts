import { Component, computed, input } from '@angular/core';
import { ProductDetails } from '../../../core/models/api.models';
import { formatDateTime } from '../../../shared/format/date-time';
import { unitLabel } from '../../../shared/format/pack-size';
import { UahPipe } from '../../../shared/format/uah.pipe';

/** "Порівняння цін у магазинах": every store's offer, the best one highlighted. */
@Component({
  selector: 'app-offers-table',
  imports: [UahPipe],
  templateUrl: './offers-table.html',
  styleUrl: './offers-table.css',
})
export class OffersTable {
  readonly product = input.required<ProductDetails>();

  protected readonly unit = computed(() => unitLabel(this.product().unitPriceBase));

  /** Latest price check among the offers. */
  protected readonly updatedAt = computed(() => {
    const times = this.product().offers.map((offer) => offer.updatedAt).sort();
    return times.length > 0 ? formatDateTime(times[times.length - 1]) : undefined;
  });

  /** Short store mark for the badge: «Магазин C» → «C». */
  protected storeMark(storeName: string): string {
    const words = storeName.trim().split(/\s+/);
    return (words[words.length - 1] ?? '?').charAt(0).toUpperCase();
  }

  /** How much more than the best price this offer costs, or 0. */
  protected overBest(price: number): number {
    const best = this.product().minPrice;
    return best === null ? 0 : Math.max(0, price - best);
  }
}
