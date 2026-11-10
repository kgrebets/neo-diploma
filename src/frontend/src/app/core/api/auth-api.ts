import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { LoginRequest, RegisterRequest, User } from '../models/api.models';
import { API_BASE_URL } from './api.config';

/**
 * Auth endpoints. The session lives in an HttpOnly cookie set by the API, so there are no tokens here.
 * Use `AuthStore` in components; it keeps the current user.
 */
@Service()
export class AuthApi {
  private readonly http = inject(HttpClient);

  /** GET /api/v1/auth/me; 401 when not signed in. */
  me(): Observable<User> {
    return this.http.get<User>(`${API_BASE_URL}/auth/me`);
  }

  /** POST /api/v1/auth/login; 401 on wrong email or password. */
  login(request: LoginRequest): Observable<User> {
    return this.http.post<User>(`${API_BASE_URL}/auth/login`, request);
  }

  /** POST /api/v1/auth/register; 409 when the email is taken, 400 with per-field errors. */
  register(request: RegisterRequest): Observable<User> {
    return this.http.post<User>(`${API_BASE_URL}/auth/register`, request);
  }

  /** POST /api/v1/auth/logout */
  logout(): Observable<void> {
    return this.http.post<void>(`${API_BASE_URL}/auth/logout`, null);
  }
}
