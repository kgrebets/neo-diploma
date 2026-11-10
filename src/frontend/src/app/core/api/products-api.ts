import { httpResource, HttpResourceRef } from '@angular/common/http';
import { Service } from '@angular/core';
import { PagedResult, ProductListItem, ProductListParams } from '../models/api.models';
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
