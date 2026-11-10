import { Component, computed, input } from '@angular/core';
import { CartItemInfo, CartStoreGroup } from '../../../core/models/api.models';
import { pluralUk } from '../../../shared/format/plural';
import { UahPipe } from '../../../shared/format/uah.pipe';
import { CartLine } from '../cart-line/cart-line';

/** What to buy in one store under the chosen plan. */
@Component({
  selector: 'app-store-group',
  imports: [CartLine, UahPipe],
  template: `
    <section class="group" [class.group--first]="highlight()" [attr.aria-label]="group().storeName">
      <div class="group__head">
        <div class="group__store">
          <span class="group__mark" aria-hidden="true">{{ mark() }}</span>
          <div>
            <h3 class="group__name">{{ group().storeName }}</h3>
            <p class="group__sub">{{ unitsLabel() }} · {{ group().subtotal | uah }}</p>
          </div>
        </div>
        <a class="bk-btn-ghost group__go" [href]="group().websiteUrl" target="_blank" rel="noopener noreferrer">
          Перейти в магазин ↗
        </a>
      </div>
      @for (line of group().lines; track line.productId) {
        @if (items().get(line.productId); as item) {
          <app-cart-line [line]="line" [item]="item" [storeId]="group().storeId" />
        }
      }
    </section>
  `,
  styles: `
    .group {
      overflow: hidden;
      border: 1px solid var(--bk-color-border-soft);
      border-radius: 24px;
      background: #fff;
    }

    .group__head {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 12px 20px;
      padding: 20px 24px;
      border-bottom: 1px solid var(--bk-color-border-soft);
      background: var(--bk-color-bg);
    }

    .group--first .group__head {
      background: #f2f8f4;
    }

    .group__store {
      display: flex;
      align-items: center;
      gap: 14px;
    }

    .group__mark {
      display: flex;
      align-items: center;
      justify-content: center;
      width: 44px;
      height: 44px;
      border-radius: 12px;
      background: var(--bk-color-dark);
      color: #fff;
      font-size: 16px;
      font-weight: 800;
    }

    .group--first .group__mark {
      background: var(--bk-color-primary);
    }

    .group__name {
      margin: 0;
      font-size: 17px;
      font-weight: 800;
    }

    .group__sub {
      margin: 2px 0 0;
      font-size: 14px;
      font-weight: 600;
      color: var(--bk-color-text-subtle);
    }

    .group__go {
      height: 44px;
      padding: 0 18px;
    }
  `,
})
export class StoreGroup {
  readonly group = input.required<CartStoreGroup>();
  readonly items = input.required<ReadonlyMap<number, CartItemInfo>>();
  readonly highlight = input(false);

  /** «Магазин C» → «C». */
  protected readonly mark = computed(() => {
    const words = this.group().storeName.trim().split(/\s+/);
    return (words[words.length - 1] ?? '?').charAt(0).toUpperCase();
  });

  protected readonly unitsLabel = computed(() => {
    const units = this.group().units;
    return `${units} ${pluralUk(units, { one: 'товар', few: 'товари', many: 'товарів' })}`;
  });
}
