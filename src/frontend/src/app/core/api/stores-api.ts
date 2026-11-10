import { httpResource, HttpResourceRef } from '@angular/common/http';
import { Service } from '@angular/core';
import { Store } from '../models/api.models';
import { API_BASE_URL } from './api.config';

/**
 * Stores endpoints. Methods create `httpResource`s, so call them from an injection
 * context, e.g. a component field: `stores = inject(StoresApi).list();`
 */
@Service()
export class StoresApi {
  /** GET /api/v1/stores */
  list(): HttpResourceRef<Store[] | undefined> {
    return httpResource<Store[]>(() => `${API_BASE_URL}/stores`);
  }
}
