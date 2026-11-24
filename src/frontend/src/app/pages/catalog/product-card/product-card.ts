import { NgOptimizedImage } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CartStore } from '../../../core/cart/cart-store';
import { ProductListItem } from '../../../core/models/api.models';
import { ToastService } from '../../../core/toast/toast-service';
import { QuantityStepper } from '../../../shared/cart/quantity-stepper';
import { pluralUk } from '../../../shared/format/plural';
import { isProductPhoto } from '../../../shared/format/product-photo';
import { UahPipe } from '../../../shared/format/uah.pipe';

/** Product card: "від 598 ₴ · у 3 магазинах", link to the product page, add-to-cart control. */
@Component({
  selector: 'app-product-card',
  imports: [NgOptimizedImage, RouterLink, QuantityStepper, UahPipe],
  templateUrl: './product-card.html',
  styleUrl: './product-card.css',
})
export class ProductCard {
  protected readonly cart = inject(CartStore);

  readonly product = input.required<ProductListItem>();

  /** Load the image eagerly with high priority; set for cards in the first row (LCP candidates). */
  readonly priority = input(false);

  protected readonly inCart = computed(() => this.cart.quantityOf(this.product().id));

  /** Store photos are shot on white: a white box lets them blend in; the category placeholder keeps the grey tile. */
  protected readonly photo = computed(() => isProductPhoto(this.product().imageUrl));

  private readonly toast = inject(ToastService);

  protected addToCart(): void {
    this.cart.add(this.product().id);
    this.toast.show(`Додано в кошик: ${this.product().name}`, { link: { label: 'До кошика →', url: '/cart' } });
  }

  protected readonly storesLabel = computed(() => {
    const count = this.product().offersCount;
    return `у ${count} ${pluralUk(count, { one: 'магазині', few: 'магазинах', many: 'магазинах' })}`;
  });
}
