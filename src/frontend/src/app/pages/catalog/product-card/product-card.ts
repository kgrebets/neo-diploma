import { NgOptimizedImage } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { ProductListItem } from '../../../core/models/api.models';
import { pluralUk } from '../../../shared/format/plural';
import { UahPipe } from '../../../shared/format/uah.pipe';

/** Product card: "від 598 ₴ · у 3 магазинах". */
@Component({
  selector: 'app-product-card',
  imports: [NgOptimizedImage, UahPipe],
  templateUrl: './product-card.html',
  styleUrl: './product-card.css',
})
export class ProductCard {
  readonly product = input.required<ProductListItem>();

  /** Load the image eagerly with high priority; set for cards in the first row (LCP candidates). */
  readonly priority = input(false);

  protected readonly storesLabel = computed(() => {
    const count = this.product().offersCount;
    return `у ${count} ${pluralUk(count, { one: 'магазині', few: 'магазинах', many: 'магазинах' })}`;
  });
}
