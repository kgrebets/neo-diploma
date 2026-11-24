import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { errorMessage } from '../../core/api/api-errors';
import { SavedCartsApi } from '../../core/api/saved-carts-api';
import { AuthDialogService } from '../../core/auth/auth-dialog-service';
import { AuthStore } from '../../core/auth/auth-store';
import { CartStore, MAX_CART_LINES } from '../../core/cart/cart-store';
import { SavedCart } from '../../core/models/api.models';
import { ToastService } from '../../core/toast/toast-service';
import { pluralUk } from '../../shared/format/plural';
import { SavedCartCard } from './saved-cart-card/saved-cart-card';

/**
 * /saved-carts: the signed-in user's saved carts, newest first, without prices.
 * «Додати в кошик» adds a saved cart to the current one and opens the cart page, where prices are calculated.
 */
@Component({
  selector: 'app-saved-carts-page',
  imports: [RouterLink, SavedCartCard],
  templateUrl: './saved-carts-page.html',
  styleUrl: './saved-carts-page.css',
})
export class SavedCartsPage {
  protected readonly auth = inject(AuthStore);
  private readonly api = inject(SavedCartsApi);
  private readonly cart = inject(CartStore);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly authDialog = inject(AuthDialogService);

  /** Loaded for the signed-in user; reloads after signing in as someone else. */
  protected readonly savedCarts = this.api.list(() => this.auth.user()?.id);

  /** Id of the cart whose delete request is in flight. */
  protected readonly deletingId = signal<number | null>(null);

  protected signIn(): void {
    void this.authDialog.open('login');
  }

  protected addToCart(saved: SavedCart): void {
    const leftOut = this.cart.merge(
      saved.items.map(({ productId, quantity }) => ({ productId, quantity })),
    );
    const note =
      leftOut === 0
        ? ''
        : `. ${leftOut} ${pluralUk(leftOut, { one: 'товар не вмістився', few: 'товари не вмістилися', many: 'товарів не вмістилися' })}: у кошику до ${MAX_CART_LINES} товарів`;
    this.toast.show(`Товари додано до кошика${note}`);
    void this.router.navigate(['/cart']);
  }

  protected async remove(saved: SavedCart): Promise<void> {
    this.deletingId.set(saved.id);
    try {
      await firstValueFrom(this.api.delete(saved.id));
      this.dropFromList(saved.id);
      this.toast.show('Кошик видалено');
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 404) {
        this.dropFromList(saved.id); // deleted already, e.g. in another tab
      } else {
        this.toast.show(errorMessage(error, 'Не вдалося видалити кошик. Спробуйте ще раз.'));
      }
    } finally {
      this.deletingId.set(null);
    }
  }

  private dropFromList(id: number): void {
    this.savedCarts.update((carts) => carts?.filter((cart) => cart.id !== id));
  }
}
