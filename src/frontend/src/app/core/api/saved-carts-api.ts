import { HttpClient, httpResource, HttpResourceRef } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { CartLine, SavedCart } from '../models/api.models';
import { API_BASE_URL } from './api.config';

/** Saved carts of the signed-in user (cookie session). Every endpoint answers 401 to a guest. */
@Service()
export class SavedCartsApi {
  private readonly http = inject(HttpClient);

  /**
   * GET /api/v1/saved-carts, newest first. Call from an injection context. No request while `enabled` is false;
   * re-runs when it becomes true again (e.g. after signing in as someone else).
   */
  list(enabled: () => unknown): HttpResourceRef<SavedCart[] | undefined> {
    return httpResource<SavedCart[]>(() => (enabled() ? `${API_BASE_URL}/saved-carts` : undefined));
  }

  /** POST /api/v1/saved-carts; 409 when 50 carts are saved already. */
  save(items: CartLine[]): Observable<SavedCart> {
    return this.http.post<SavedCart>(`${API_BASE_URL}/saved-carts`, { items });
  }

  /** DELETE /api/v1/saved-carts/{id}; 404 when it is gone already. */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${API_BASE_URL}/saved-carts/${id}`);
  }
}
