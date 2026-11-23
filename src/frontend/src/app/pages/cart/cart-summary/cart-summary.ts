import { DOCUMENT } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { CartPlan } from '../../../core/models/api.models';
import { ToastService } from '../../../core/toast/toast-service';
import { pluralUk } from '../../../shared/format/plural';
import { UahPipe } from '../../../shared/format/uah.pipe';

/** «Підсумок»: total of the chosen plan, number of stores, and one button that opens every product page in the stores. */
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
      </dl>
      <div class="total">
        <span>Разом</span>
        <b>{{ plan().total | uah }}</b>
      </div>
      <button type="button" class="bk-btn-primary" (click)="openAll()">{{ buttonLabel() }}</button>
      <p class="fine">
        Кожен товар відкриється в новій вкладці на сторінці магазину. Ціни без урахування доставки.
      </p>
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
  private readonly window = inject(DOCUMENT).defaultView;
  private readonly toast = inject(ToastService);

  readonly plan = input.required<CartPlan>();

  protected readonly units = computed(() =>
    this.plan().stores.reduce((sum, store) => sum + store.units, 0),
  );

  /** Product pages of the chosen plan, store by store. */
  private readonly urls = computed(() =>
    this.plan().stores.flatMap((store) => store.lines.map((line) => line.url)),
  );

  /** «Відкрити 4 товари в магазинах ↗». */
  protected readonly buttonLabel = computed(() => {
    const count = this.urls().length;
    return `Відкрити ${count} ${pluralUk(count, { one: 'товар', few: 'товари', many: 'товарів' })} в магазинах ↗`;
  });

  /**
   * Opens every product page in a new tab: the same as clicking «Відкрити в магазині» on each line, in one click.
   * Browsers let one click open only one pop-up unless the site is allowed to; the rest is reported.
   */
  protected openAll(): void {
    const urls = this.urls();
    const opened = urls.filter((url) => {
      const tab = this.window?.open(url, '_blank');
      if (tab) {
        tab.opener = null;
      }
      return tab !== null && tab !== undefined;
    }).length;

    if (opened < urls.length) {
      this.toast.show(
        `Браузер відкрив ${opened} з ${urls.length} вкладок. Дозвольте спливаючі вікна для цього сайту ` +
          'або відкрийте решту посиланнями «Відкрити в магазині».',
        {},
        8000,
      );
    }
  }
}
