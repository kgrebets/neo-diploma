import { Component, computed, inject, linkedSignal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { CartApi } from '../../core/api/cart-api';
import { CartItem, CartStore } from '../../core/cart/cart-store';
import { CartItemInfo, CartOptimization, UnavailableCartItem } from '../../core/models/api.models';
import { ToastService } from '../../core/toast/toast-service';
import { pluralUk } from '../../shared/format/plural';
import { CartSummary } from './cart-summary/cart-summary';
import { StoreGroup } from './store-group/store-group';
import { StrategyPicker } from './strategy-picker/strategy-picker';

/** Pause after the last quantity change before asking the server to recalculate. */
export const RECALCULATE_DEBOUNCE_MS = 250;

const sameLines = (a: CartItem[], b: CartItem[]) =>
  a.length === b.length && a.every((line, i) => line.productId === b[i].productId && line.quantity === b[i].quantity);

/**
 * Cart page: /cart. The cart lives in the browser (CartStore); prices, store groups and both purchase plans
 * come from POST /api/v1/optimize, recalculated whenever the cart changes.
 */
@Component({
  selector: 'app-cart-page',
  imports: [RouterLink, StrategyPicker, StoreGroup, CartSummary],
  templateUrl: './cart-page.html',
  styleUrl: './cart-page.css',
})
export class CartPage {
  protected readonly cart = inject(CartStore);
  private readonly toast = inject(ToastService);

  /** The cart, debounced so that several "+" clicks lead to one request. */
  private readonly linesToOptimize = toSignal(
    toObservable(this.cart.lines).pipe(debounceTime(RECALCULATE_DEBOUNCE_MS), distinctUntilChanged(sameLines)),
    { initialValue: this.cart.lines() },
  );

  protected readonly optimization = inject(CartApi).optimize(() => {
    const lines = this.linesToOptimize();
    return lines.length > 0 ? lines : undefined;
  });

  /** Last result, kept on screen while the next recalculation is in flight. */
  protected readonly result = linkedSignal<CartOptimization | undefined, CartOptimization | undefined>({
    source: () => (this.optimization.hasValue() ? this.optimization.value() : undefined),
    computation: (value, previous) => value ?? previous?.value,
  });

  /** True while totals may lag behind the cart (debounce pending or request in flight). */
  protected readonly updating = computed(
    () => this.optimization.isLoading() || !sameLines(this.linesToOptimize(), this.cart.lines()),
  );

  protected readonly cheapest = computed(() => this.result()?.plans.find((plan) => plan.strategy === 'minTotalPrice'));
  protected readonly fewest = computed(() => this.result()?.plans.find((plan) => plan.strategy === 'minStores'));
  protected readonly plan = computed(() => (this.cart.strategy() === 'minStores' ? this.fewest() : this.cheapest()));

  protected readonly itemsById = computed<ReadonlyMap<number, CartItemInfo>>(
    () => new Map((this.result()?.items ?? []).map((item) => [item.productId, item])),
  );

  /** Store groups of the chosen plan without lines that were just removed from the cart. */
  protected readonly groups = computed(() =>
    (this.plan()?.stores ?? [])
      .map((group) => ({ ...group, lines: group.lines.filter((line) => this.cart.quantityOf(line.productId) > 0) }))
      .filter((group) => group.lines.length > 0),
  );

  protected readonly unavailable = computed(() =>
    (this.result()?.unavailable ?? []).filter((item) => this.cart.quantityOf(item.productId) > 0),
  );

  protected readonly countLabel = computed(() => {
    const count = this.cart.count();
    return `${count} ${pluralUk(count, { one: 'товар', few: 'товари', many: 'товарів' })}`;
  });

  protected clear(): void {
    const previous = this.cart.clear();
    this.toast.show('Кошик очищено', { action: { label: 'Повернути', run: () => this.cart.replace(previous) } });
  }

  protected removeUnavailable(item: UnavailableCartItem): void {
    this.cart.remove(item.productId);
  }
}
