import { httpResource, HttpResourceRef } from '@angular/common/http';
import { Service } from '@angular/core';
import { Category } from '../models/api.models';
import { API_BASE_URL } from './api.config';

/**
 * Categories endpoints. Methods create `httpResource`s, so call them from an injection
 * context, e.g. a component field: `categories = inject(CategoriesApi).list();`
 */
@Service()
export class CategoriesApi {
  /** GET /api/v1/categories */
  list(): HttpResourceRef<Category[] | undefined> {
    return httpResource<Category[]>(() => `${API_BASE_URL}/categories`);
  }
}
