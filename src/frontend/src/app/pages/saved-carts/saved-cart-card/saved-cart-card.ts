import { NgOptimizedImage } from '@angular/common';
import { Component, computed, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SavedCart } from '../../../core/models/api.models';
import { formatDateTimeWithYear } from '../../../shared/format/date-time';
import { pluralUk } from '../../../shared/format/plural';
import { isProductPhoto } from '../../../shared/format/product-photo';

/** One saved cart: when it was saved, its products (no prices), «Додати в кошик» and deletion with a confirmation. */
@Component({
  selector: 'app-saved-cart-card',
  imports: [NgOptimizedImage, RouterLink],
  templateUrl: './saved-cart-card.html',
  styleUrl: './saved-cart-card.css',
})
export class SavedCartCard {
  readonly cart = input.required<SavedCart>();
  /** Delete request in flight. */
  readonly deleting = input(false);

  readonly addToCart = output<SavedCart>();
  readonly remove = output<SavedCart>();

  protected readonly confirming = signal(false);

  protected readonly title = computed(() => formatDateTimeWithYear(this.cart().createdAt));
  protected readonly titleId = computed(() => `saved-cart-${this.cart().id}`);

  protected readonly countLabel = computed(() => {
    const count = this.cart().items.length;
    return `${count} ${pluralUk(count, { one: 'товар', few: 'товари', many: 'товарів' })}`;
  });

  protected readonly isPhoto = isProductPhoto;
}
