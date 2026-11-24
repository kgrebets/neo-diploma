import { inject, Service, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AuthApi } from '../api/auth-api';
import { LoginRequest, RegisterRequest, User } from '../models/api.models';

/** Current user for the whole app. Restores the session (GET /auth/me) when first used. */
@Service()
export class AuthStore {
  private readonly api = inject(AuthApi);
  private readonly currentUser = signal<User | null>(null);
  private readonly sessionChecked = signal(false);

  /** Signed-in user, or null for a guest. */
  readonly user = this.currentUser.asReadonly();

  /** False until the session check (GET /auth/me) has answered: until then «null» may still become a user. */
  readonly ready = this.sessionChecked.asReadonly();

  constructor() {
    this.api.me().subscribe({
      next: (user) => {
        this.currentUser.set(user);
        this.sessionChecked.set(true);
      },
      error: () => {
        this.currentUser.set(null); // 401: guest
        this.sessionChecked.set(true);
      },
    });
  }

  async login(request: LoginRequest): Promise<User> {
    const user = await firstValueFrom(this.api.login(request));
    this.currentUser.set(user);
    return user;
  }

  async register(request: RegisterRequest): Promise<User> {
    const user = await firstValueFrom(this.api.register(request));
    this.currentUser.set(user);
    return user;
  }

  async logout(): Promise<void> {
    await firstValueFrom(this.api.logout());
    this.currentUser.set(null);
  }
}
