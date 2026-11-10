import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map } from 'rxjs';
import { pluralUk } from '../../shared/format/plural';
import { Logo } from '../logo/logo';

@Component({
  selector: 'app-header',
  imports: [RouterLink, Logo],
  templateUrl: './header.html',
  styleUrl: './header.css',
})
export class Header {
  private readonly router = inject(Router);

  /** `q` from the current URL, so the search box shows what the catalog is filtered by. */
  protected readonly currentQuery = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.router.parseUrl(this.router.url).queryParamMap.get('q') ?? ''),
    ),
    { initialValue: '' },
  );

  /** The cart is not implemented yet (docs/roadmap.md); the badge appears once it has items. */
  protected readonly cartCount = signal(0);

  protected readonly cartLabel = computed(() => {
    const count = this.cartCount();
    return count === 0
      ? 'Кошик'
      : `Кошик, ${count} ${pluralUk(count, { one: 'товар', few: 'товари', many: 'товарів' })}`;
  });

  protected search(event: Event, query: string): void {
    event.preventDefault();
    const q = query.trim();
    void this.router.navigate(['/catalog'], { queryParams: q ? { q } : {} });
  }
}
