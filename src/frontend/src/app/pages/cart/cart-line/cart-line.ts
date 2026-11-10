import { NgOptimizedImage } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CartStore } from '../../../core/cart/cart-store';
import { CartItemInfo, CartPlanLine } from '../../../core/models/api.models';
import { ToastService } from '../../../core/toast/toast-service';
import { QuantityStepper } from '../../../shared/cart/quantity-stepper';
import { PackSizePipe } from '../../../shared/format/pack-size';
import { UahPipe } from '../../../shared/format/uah.pipe';

/** One product inside a store group: prices elsewhere, quantity, line total, removal with undo. */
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
  readonly storeId = input.required<number>();

  /** Taken from the cart right away; server totals catch up after the next recalculation. */
  protected readonly quantity = computed(() => this.cart.quantityOf(this.item().productId));

  /** Offers of the other stores, for «В інших: …». */
  protected readonly otherOffers = computed(() => this.item().offers.filter((offer) => offer.storeId !== this.storeId()));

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
