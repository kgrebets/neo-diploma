import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CategoriesApi } from '../../core/api/categories-api';
import { ProductsApi } from '../../core/api/products-api';
import { pluralUk } from '../../shared/format/plural';
import { ProductCard } from './product-card/product-card';

const PAGE_SIZE = 20;

/**
 * Search results and category listing: /catalog?q=...&category=...&page=...
 * Data: GET /api/v1/products (filtered) and GET /api/v1/categories (filter chips).
 */
@Component({
  selector: 'app-catalog',
  imports: [RouterLink, ProductCard],
  templateUrl: './catalog.html',
  styleUrl: './catalog.css',
})
export class Catalog {
  // Bound from URL query params via withComponentInputBinding().
  readonly q = input<string>();
  readonly category = input<string>();
  readonly page = input<string>();

  protected readonly currentPage = computed(() => {
    const page = Number(this.page());
    return Number.isInteger(page) && page >= 1 ? page : 1;
  });

  protected readonly categories = inject(CategoriesApi).list();

  protected readonly products = inject(ProductsApi).list(() => ({
    q: this.q(),
    category: this.category(),
    page: this.currentPage(),
    limit: PAGE_SIZE,
  }));

  protected readonly title = computed(() => {
    const query = this.q()?.trim();
    const slug = this.category();
    // While categories are still loading (or the slug is unknown) fall back to a neutral title.
    const categoryName = slug
      ? ((this.categories.hasValue() ? this.categories.value().find((c) => c.slug === slug)?.name : undefined) ??
        'Каталог')
      : undefined;

    if (categoryName && query) {
      return `${categoryName}: «${query}»`;
    }
    if (categoryName) {
      return categoryName;
    }
    return query ? `Результати пошуку: «${query}»` : 'Усі товари';
  });

  protected readonly foundLabel = computed(() => {
    if (!this.products.hasValue()) {
      return '';
    }
    const count = this.products.value().totalCount;
    return `Знайдено ${count} ${pluralUk(count, { one: 'товар', few: 'товари', many: 'товарів' })}`;
  });

  protected readonly totalPages = computed(() => {
    if (!this.products.hasValue()) {
      return 1;
    }
    const { totalCount, limit } = this.products.value();
    return Math.max(1, Math.ceil(totalCount / limit));
  });

  protected readonly placeholders = Array.from({ length: 8 }, (_, index) => index);

  /** Query params for a page link; page 1 is the default, so it is left out of the URL. */
  protected pageParams(page: number): { page: number | null } {
    return { page: page > 1 ? page : null };
  }
}
