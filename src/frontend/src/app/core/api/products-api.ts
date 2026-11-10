import { httpResource, HttpResourceRef } from '@angular/common/http';
import { Service } from '@angular/core';
import { PagedResult, ProductDetails, ProductListItem, ProductListParams } from '../models/api.models';
import { API_BASE_URL } from './api.config';

/**
 * Products endpoints. Methods create `httpResource`s, so call them from an injection
 * context, e.g. a component field: `products = inject(ProductsApi).list(() => ({ ... }));`
 */
@Service()
export class ProductsApi {
  /** GET /api/v1/products?q=&category=&page=&limit=; re-fetches whenever `params` changes. */
  list(params: () => ProductListParams): HttpResourceRef<PagedResult<ProductListItem> | undefined> {
    return httpResource<PagedResult<ProductListItem>>(() => ({
      url: `${API_BASE_URL}/products`,
      params: withoutEmptyValues(params()),
    }));
  }

  /** GET /api/v1/products/{id}; no request while `id` returns undefined. 404 when the product does not exist. */
  details(id: () => number | undefined): HttpResourceRef<ProductDetails | undefined> {
    return httpResource<ProductDetails>(() => {
      const productId = id();
      return productId === undefined ? undefined : `${API_BASE_URL}/products/${productId}`;
    });
  }

  /** GET /api/v1/products/{id}/similar: alternatives from the same category. */
  similar(id: () => number | undefined): HttpResourceRef<ProductListItem[] | undefined> {
    return httpResource<ProductListItem[]>(() => {
      const productId = id();
      return productId === undefined ? undefined : `${API_BASE_URL}/products/${productId}/similar`;
    });
  }
}

/** Drops undefined and blank values so they are not sent as empty query parameters. */
function withoutEmptyValues(params: ProductListParams): Record<string, string | number> {
  const result: Record<string, string | number> = {};
  for (const [key, value] of Object.entries(params)) {
    if (typeof value === 'number') {
      result[key] = value;
    } else if (typeof value === 'string' && value.trim() !== '') {
      result[key] = value.trim();
    }
  }
  return result;
}
