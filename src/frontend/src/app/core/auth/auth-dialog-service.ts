import { Service } from '@angular/core';

export type AuthDialogMode = 'login' | 'register' | 'profile';

/** What the service needs from the dialog component (layout/auth-dialog), which registers itself. */
export interface AuthDialogHost {
  open(mode: AuthDialogMode): void;
}

/**
 * Opens the sign-in / profile dialog from anywhere, e.g. «Зберегти кошик» for a guest.
 * The dialog lives once, in the header.
 */
@Service()
export class AuthDialogService {
  private host?: AuthDialogHost;
  private pending?: (signedIn: boolean) => void;

  attach(host: AuthDialogHost): void {
    this.host = host;
  }

  /** Opens the dialog; resolves when it closes: true if a user is signed in by then. */
  open(mode: AuthDialogMode = 'login'): Promise<boolean> {
    this.pending?.(false);
    return new Promise((resolve) => {
      this.pending = resolve;
      if (this.host) {
        this.host.open(mode);
      } else {
        this.closed(false);
      }
    });
  }

  /** Called by the dialog whenever it closes. */
  closed(signedIn: boolean): void {
    const pending = this.pending;
    this.pending = undefined;
    pending?.(signedIn);
  }
}
