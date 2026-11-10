import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { StoresApi } from '../../../core/api/stores-api';
import { pluralUk } from '../../../shared/format/plural';

/** Main promo banner: headline, CTAs, illustration and the price comparison card. */
@Component({
  selector: 'app-hero',
  imports: [RouterLink],
  templateUrl: './hero.html',
  styleUrl: './hero.css',
})
export class Hero {
  private readonly stores = inject(StoresApi).list();

  /** "Порівнюємо ціни в 3 інтернет-магазинах": the count comes from GET /api/v1/stores. */
  protected readonly storesBadge = computed(() => {
    const count = this.stores.hasValue() ? this.stores.value().length : 0;
    if (count === 0) {
      return 'Порівнюємо ціни в інтернет-магазинах';
    }
    const word = pluralUk(count, { one: 'інтернет-магазині', few: 'інтернет-магазинах', many: 'інтернет-магазинах' });
    return `Порівнюємо ціни в ${count} ${word}`;
  });
}
