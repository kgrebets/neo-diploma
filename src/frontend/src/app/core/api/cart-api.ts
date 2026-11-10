import { httpResource, HttpResourceRef } from '@angular/common/http';
import { Service } from '@angular/core';
import { CartLine, CartOptimization } from '../models/api.models';
import { API_BASE_URL } from './api.config';

/**
 * Cart optimization. Methods create `httpResource`s, so call them from an injection
 * context, e.g. a component field: `optimization = inject(CartApi).optimize(() => lines());`
 */
@Service()
export class CartApi {
  /** POST /api/v1/optimize; re-runs when `lines` changes, no request while it returns undefined. */
  optimize(lines: () => CartLine[] | undefined): HttpResourceRef<CartOptimization | undefined> {
    return httpResource<CartOptimization>(() => {
      const items = lines();
      return items === undefined ? undefined : { url: `${API_BASE_URL}/optimize`, method: 'POST', body: { items } };
    });
  }
}
