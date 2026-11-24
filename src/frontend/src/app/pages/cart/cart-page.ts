import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged, firstValueFrom } from 'rxjs';
import { errorMessage } from '../../core/api/api-errors';
import { CartApi } from '../../core/api/cart-api';
import { SavedCartsApi } from '../../core/api/saved-carts-api';
import { AuthDialogService } from '../../core/auth/auth-dialog-service';
import { AuthStore } from '../../core/auth/auth-store';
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
  private readonly auth = inject(AuthStore);
  private readonly authDialog = inject(AuthDialogService);
  private readonly savedCarts = inject(SavedCartsApi);

  /** «Зберегти кошик» request in flight. */
  protected readonly saving = signal(false);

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

  /**
   * Saves the cart on the server as it is now (its title is the date and time). A guest signs in first;
   * the cart is saved right after a successful sign-in, nothing happens if the dialog is closed.
   */
  protected async saveCart(): Promise<void> {
    if (this.auth.user() === null && !(await this.authDialog.open('login'))) {
      return;
    }
    const lines = this.cart.lines();
    if (lines.length === 0 || this.saving()) {
      return;
    }

    this.saving.set(true);
    try {
      await firstValueFrom(this.savedCarts.save(lines));
      this.toast.show('Кошик збережено', { link: { label: 'Збережені кошики →', url: '/saved-carts' } });
    } catch (error) {
      this.toast.show(errorMessage(error, 'Не вдалося зберегти кошик. Спробуйте ще раз.'));
    } finally {
      this.saving.set(false);
    }
  }

  protected removeUnavailable(item: UnavailableCartItem): void {
    this.cart.remove(item.productId);
  }
}
