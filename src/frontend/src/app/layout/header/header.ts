import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthStore } from '../../core/auth/auth-store';
import { CartStore } from '../../core/cart/cart-store';
import { pluralUk } from '../../shared/format/plural';
import { AuthDialog } from '../auth-dialog/auth-dialog';
import { Logo } from '../logo/logo';
import { SearchBox } from '../search-box/search-box';

@Component({
  selector: 'app-header',
  imports: [RouterLink, RouterLinkActive, Logo, SearchBox, AuthDialog],
  templateUrl: './header.html',
  styleUrl: './header.css',
})
export class Header {
  protected readonly auth = inject(AuthStore);

  /** Number of different products in the guest cart; the badge appears once it has items. */
  protected readonly cartCount = inject(CartStore).count;

  protected readonly cartLabel = computed(() => {
    const count = this.cartCount();
    return count === 0
      ? 'Кошик'
      : `Кошик, ${count} ${pluralUk(count, { one: 'товар', few: 'товари', many: 'товарів' })}`;
  });
}
