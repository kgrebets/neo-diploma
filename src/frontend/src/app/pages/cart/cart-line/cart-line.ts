import { NgOptimizedImage } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CartStore } from '../../../core/cart/cart-store';
import { CartItemInfo, CartPlanLine } from '../../../core/models/api.models';
import { ToastService } from '../../../core/toast/toast-service';
import { QuantityStepper } from '../../../shared/cart/quantity-stepper';
import { PackSizePipe } from '../../../shared/format/pack-size';
import { isProductPhoto } from '../../../shared/format/product-photo';
import { UahPipe } from '../../../shared/format/uah.pipe';

/** One product inside a store group: quantity, line total, link to the store, removal with undo. */
@Component({
  selector: 'app-cart-line',
  imports: [NgOptimizedImage, RouterLink, QuantityStepper, PackSizePipe, UahPipe],
  templateUrl: './cart-line.html',
  styleUrl: './cart-line.css',
})
export class CartLine {
  private readonly cart = inject(CartStore);
  private readonly toast = inject(ToastService);

  readonly line = input.required<CartPlanLine>();
  readonly item = input.required<CartItemInfo>();

  /** Taken from the cart right away; server totals catch up after the next recalculation. */
  protected readonly quantity = computed(() => this.cart.quantityOf(this.item().productId));

  /** Store photos are shot on white: a white box lets them blend in; the category placeholder keeps the grey tile. */
  protected readonly photo = computed(() => isProductPhoto(this.item().imageUrl));

  /** Never below 1 here: removing is the trash button's job (with undo). */
  protected step(delta: -1 | 1): void {
    this.cart.setQuantity(this.item().productId, Math.max(1, this.cart.quantityOf(this.item().productId) + delta));
  }

  protected remove(): void {
    const { productId, name } = this.item();
    const quantity = this.quantity();
    this.cart.remove(productId);
    this.toast.show(`Видалено: ${name}`, {
      action: { label: 'Повернути', run: () => this.cart.setQuantity(productId, quantity) },
    });
  }
}
