import { Component, computed, inject, input, linkedSignal } from '@angular/core';
import { CartStore, MAX_CART_QUANTITY } from '../../../core/cart/cart-store';
import { ProductDetails } from '../../../core/models/api.models';
import { ToastService } from '../../../core/toast/toast-service';
import { QuantityStepper } from '../../../shared/cart/quantity-stepper';
import { unitLabel } from '../../../shared/format/pack-size';
import { UahPipe } from '../../../shared/format/uah.pipe';

/** Best price right now, quantity and "Додати в кошик". */
@Component({
  selector: 'app-buy-box',
  imports: [QuantityStepper, UahPipe],
  templateUrl: './buy-box.html',
  styleUrl: './buy-box.css',
})
export class BuyBox {
  private readonly cart = inject(CartStore);
  private readonly toast = inject(ToastService);

  readonly product = input.required<ProductDetails>();

  /** Quantity to add; starts at 1 again when another product (e.g. another pack size) is opened. */
  protected readonly quantity = linkedSignal({ source: () => this.product().id, computation: () => 1 });

  protected readonly bestOffer = computed(() => this.product().offers.find((offer) => offer.isBest));
  protected readonly unit = computed(() => unitLabel(this.product().unitPriceBase));
  protected readonly inCart = computed(() => this.cart.quantityOf(this.product().id));

  protected step(delta: -1 | 1): void {
    this.quantity.update((quantity) => Math.min(MAX_CART_QUANTITY, Math.max(1, quantity + delta)));
  }

  protected add(): void {
    const quantity = this.quantity();
    this.cart.add(this.product().id, quantity);
    this.toast.show(`Додано в кошик: ${this.product().name}${quantity > 1 ? ` × ${quantity}` : ''}`, {
      link: { label: 'До кошика →', url: '/cart' },
    });
  }
}
