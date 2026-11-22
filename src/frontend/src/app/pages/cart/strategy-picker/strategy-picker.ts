import { Component, computed, input, output } from '@angular/core';
import { CartPlan, CartStrategy } from '../../../core/models/api.models';
import { percentChange } from '../../../shared/format/percent';
import { pluralUk } from '../../../shared/format/plural';
import { UahPipe } from '../../../shared/format/uah.pipe';

/** «Як купити вигідніше»: the two purchase plans with their totals, as radio cards. */
@Component({
  selector: 'app-strategy-picker',
  imports: [UahPipe],
  templateUrl: './strategy-picker.html',
  styleUrl: './strategy-picker.css',
})
export class StrategyPicker {
  readonly cheapest = input.required<CartPlan>();
  readonly fewest = input.required<CartPlan>();
  readonly selected = input.required<CartStrategy>();
  readonly picked = output<CartStrategy>();

  /** How much more the "fewest stores" plan costs. */
  protected readonly extraCost = computed(() => this.fewest().total - this.cheapest().total);

  /** The same difference relative to the minimum total: "+6,5%". */
  protected readonly extraPercent = computed(() =>
    percentChange(this.fewest().total, this.cheapest().total),
  );

  protected readonly fewestTitle = computed(() =>
    this.fewest().storesCount <= 1 ? 'Все в одному магазині' : 'Мінімум магазинів',
  );

  protected readonly fewestDescription = computed(() => {
    const plan = this.fewest();
    return plan.storesCount <= 1
      ? `Одне замовлення: ${plan.stores[0]?.storeName ?? ''}`
      : `Найменше замовлень: ${this.storesNote(plan)}`;
  });

  protected readonly fewestNote = computed(() => {
    if (this.extraCost() > 0) {
      return '';
    }
    return this.fewest().storesCount < this.cheapest().storesCount
      ? 'Та сама сума — менше замовлень'
      : 'Збігається з мінімальною сумою';
  });

  /** «2 магазини · Магазин A і Магазин C». */
  protected storesNote(plan: CartPlan): string {
    const names = plan.stores
      .map((store) => store.storeName)
      .sort((a, b) => a.localeCompare(b, 'uk'));
    const list =
      names.length > 1
        ? `${names.slice(0, -1).join(', ')} і ${names[names.length - 1]}`
        : (names[0] ?? '');
    const count = plan.storesCount;
    return `${count} ${pluralUk(count, { one: 'магазин', few: 'магазини', many: 'магазинів' })} · ${list}`;
  }
}
