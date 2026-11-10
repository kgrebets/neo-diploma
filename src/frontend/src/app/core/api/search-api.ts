import { httpResource, HttpResourceRef } from '@angular/common/http';
import { Service } from '@angular/core';
import { Suggestions } from '../models/api.models';
import { API_BASE_URL } from './api.config';

/** Minimum query length the API accepts for suggestions. */
export const SUGGEST_MIN_CHARS = 3;
export const SUGGEST_LIMIT = 7;

/**
 * Search suggestions. Methods create `httpResource`s, so call them from an injection
 * context, e.g. a component field: `suggestions = inject(SearchApi).suggestions(() => query());`
 */
@Service()
export class SearchApi {
  /** GET /api/v1/autocomplete?q=&limit=; no request while `query` returns undefined. */
  suggestions(query: () => string | undefined): HttpResourceRef<Suggestions | undefined> {
    return httpResource<Suggestions>(() => {
      const q = query();
      return q === undefined ? undefined : { url: `${API_BASE_URL}/autocomplete`, params: { q, limit: SUGGEST_LIMIT } };
    });
  }
}
