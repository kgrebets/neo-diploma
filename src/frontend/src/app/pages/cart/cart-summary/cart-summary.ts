import { DOCUMENT } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { CartPlan } from '../../../core/models/api.models';
import { UahPipe } from '../../../shared/format/uah.pipe';

/** «Підсумок»: total of the chosen plan, number of stores and savings. */
@Component({
  selector: 'app-cart-summary',
  imports: [UahPipe],
  template: `
    <div class="card">
      <h2 class="card__title">Підсумок</h2>
      <dl class="rows">
        <div>
          <dt>Товари, {{ units() }} шт.</dt>
          <dd>{{ plan().total | uah }}</dd>
        </div>
        <div>
          <dt>Магазинів</dt>
          <dd>{{ plan().storesCount }}</dd>
        </div>
        @if (savings() > 0) {
          <div class="rows__save">
            <dt>Ваша економія</dt>
            <dd>{{ savings() | uah }}</dd>
          </div>
        }
      </dl>
      <div class="total">
        <span>Разом</span>
        <b>{{ plan().total | uah }}</b>
      </div>
      <button type="button" class="bk-btn-primary" (click)="goToStores()">Перейти до магазинів →</button>
      <p class="fine">Економія — порівняно з найвищими цінами на ці товари. Ціни без урахування доставки.</p>
    </div>
  `,
  styles: `
    :host {
      display: block;
    }

    .card {
      display: flex;
      flex-direction: column;
      gap: 18px;
      padding: 28px;
      border: 1px solid var(--bk-color-border-soft);
      border-radius: 24px;
      background: #fff;
    }

    .card__title {
      margin: 0;
      font: 600 20px var(--bk-font-display);
    }

    .rows {
      display: flex;
      flex-direction: column;
      gap: 12px;
      margin: 0;
      font-size: 15px;
      font-weight: 600;
    }

    .rows div {
      display: flex;
      justify-content: space-between;
      gap: 12px;
    }

    .rows dt {
      color: var(--bk-color-text-subtle);
    }

    .rows dd {
      margin: 0;
    }

    .rows .rows__save {
      margin: 0 -14px;
      padding: 12px 14px;
      border-radius: 14px;
      background: var(--bk-color-primary-soft);
      color: var(--bk-color-primary-hover);
      font-weight: 800;
    }

    .rows .rows__save dt {
      color: inherit;
    }

    .total {
      display: flex;
      align-items: baseline;
      justify-content: space-between;
      gap: 12px;
      padding-top: 18px;
      border-top: 1px solid #eef1ec;
      font-size: 16px;
      font-weight: 700;
    }

    .total b {
      font: 700 32px var(--bk-font-display);
      letter-spacing: -0.03em;
    }

    .fine {
      margin: 0;
      font-size: 13px;
      line-height: 1.5;
      text-align: center;
      color: var(--bk-color-text-subtle);
    }
  `,
})
export class CartSummary {
  private readonly document = inject(DOCUMENT);

  readonly plan = input.required<CartPlan>();
  readonly maxTotal = input.required<number>();

  protected readonly units = computed(() => this.plan().stores.reduce((sum, store) => sum + store.units, 0));
  protected readonly savings = computed(() => this.maxTotal() - this.plan().total);

  /** We cannot place orders in the stores, so the button leads to the per-store links. */
  protected goToStores(): void {
    const groups = this.document.getElementById('cart-groups');
    groups?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    groups?.querySelector<HTMLElement>('.group__go')?.focus({ preventScroll: true });
  }
}
