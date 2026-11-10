import { Component, input } from '@angular/core';
import { ProductDetails } from '../../../core/models/api.models';
import { PackSizePipe } from '../../../shared/format/pack-size';

/** Description and characteristics of the product. */
@Component({
  selector: 'app-product-info',
  imports: [PackSizePipe],
  template: `
    <div class="panel panel--wide">
      <h2 class="panel__title">Опис</h2>
      <p class="description">
        {{ product().description ?? 'Опис з’явиться після імпорту даних із магазинів.' }}
      </p>
    </div>
    <div class="panel">
      <h2 class="panel__title">Характеристики</h2>
      <dl class="specs">
        <dt>Бренд</dt>
        <dd>{{ product().brand }}</dd>
        <dt>Категорія</dt>
        <dd>{{ product().category.name }}</dd>
        @for (attribute of product().attributes; track attribute.name) {
          <dt>{{ attribute.name }}</dt>
          <dd>{{ attribute.value }}</dd>
        }
        <dt>Фасування</dt>
        <dd>{{ product().packSize | packSize }}</dd>
      </dl>
    </div>
  `,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      gap: 24px;
    }

    .panel {
      flex: 1 1 360px;
      min-width: 0;
      padding: 32px;
      border: 1px solid var(--bk-color-border-soft);
      border-radius: 24px;
      background: #fff;
    }

    .panel--wide {
      flex-basis: 520px;
    }

    .panel__title {
      margin: 0 0 16px;
      font: 600 18px var(--bk-font-display);
    }

    .description {
      margin: 0;
      font-size: 16px;
      line-height: 1.65;
      color: var(--bk-color-text-secondary);
    }

    .specs {
      display: grid;
      grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
      margin: 0;
      font-size: 15px;
      font-weight: 600;
    }

    .specs dt,
    .specs dd {
      margin: 0;
      padding: 12px 0;
      border-bottom: 1px solid #eef1ec;
    }

    .specs dt {
      color: var(--bk-color-text-subtle);
    }

    .specs dt:last-of-type,
    .specs dd:last-of-type {
      border-bottom: 0;
    }

    @media (max-width: 640px) {
      .panel {
        padding: 24px 20px;
      }
    }
  `,
})
export class ProductInfo {
  readonly product = input.required<ProductDetails>();
}
