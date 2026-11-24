import { NgOptimizedImage } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { keepWhileLoading } from '../../core/api/keep-while-loading';
import { ProductsApi } from '../../core/api/products-api';
import { categoryColor } from '../../shared/format/category-colors';
import { PackSizePipe } from '../../shared/format/pack-size';
import { pluralUk } from '../../shared/format/plural';
import { isProductPhoto } from '../../shared/format/product-photo';
import { UahPipe } from '../../shared/format/uah.pipe';
import { ProductCard } from '../catalog/product-card/product-card';
import { BuyBox } from './buy-box/buy-box';
import { OffersTable } from './offers-table/offers-table';
import { ProductInfo } from './product-info/product-info';

/**
 * Product page: /product/:id. Data: GET /api/v1/products/{id} and /similar.
 * Design: the product page prototype (pack sizes, best price, store comparison, description, alternatives).
 */
@Component({
  selector: 'app-product-page',
  imports: [RouterLink, NgOptimizedImage, BuyBox, OffersTable, ProductInfo, ProductCard, PackSizePipe, UahPipe],
  templateUrl: './product-page.html',
  styleUrl: './product-page.css',
})
export class ProductPage {
  /** Route parameter (withComponentInputBinding). */
  readonly id = input.required<string>();

  protected readonly productId = computed(() => {
    const id = Number(this.id());
    return Number.isInteger(id) && id > 0 ? id : undefined;
  });

  private readonly api = inject(ProductsApi);
  protected readonly product = this.api.details(() => this.productId());
  protected readonly similar = this.api.similar(() => this.productId());

  /** What the page shows: while another pack size loads, the previous one stays (dimmed, with a progress bar). */
  protected readonly shown = keepWhileLoading(this.product);
  protected readonly shownSimilar = keepWhileLoading(this.similar);

  /** Another product or pack size is loading over the one on screen (the first load shows the skeleton instead). */
  protected readonly switching = computed(() => this.product.isLoading() && this.shown() !== undefined);

  protected readonly notFound = computed(() => {
    const error = this.product.error();
    return this.productId() === undefined || (error instanceof HttpErrorResponse && error.status === 404);
  });

  protected readonly availability = computed(() => {
    const product = this.shown();
    if (product === undefined) {
      return '';
    }
    const stores = product.offers.filter((offer) => offer.inStock).length;
    return stores === 0
      ? 'Немає в наявності'
      : `Є в ${stores} ${pluralUk(stores, { one: 'магазині', few: 'магазинах', many: 'магазинах' })}`;
  });

  protected readonly galleryColor = computed(() => {
    const product = this.shown();
    if (product === undefined) {
      return undefined;
    }

    // A photo has its own (mostly white) background; the pastel tile is for the category placeholder.
    return isProductPhoto(product.imageUrl) ? 'var(--bk-color-surface)' : categoryColor(product.category.id - 1);
  });

  constructor() {
    const title = inject(Title);
    effect(() => {
      if (this.product.hasValue()) {
        title.setTitle(`${this.product.value().name} — BuyKo`);
      }
    });
  }
}
