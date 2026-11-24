import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import {
  email,
  FieldTree,
  form,
  FormField,
  maxLength,
  minLength,
  pattern,
  required,
  submit,
  ValidationError,
} from '@angular/forms/signals';
import { errorMessage, problemOf } from '../../core/api/api-errors';
import { AuthDialogHost, AuthDialogMode, AuthDialogService } from '../../core/auth/auth-dialog-service';
import { AuthStore } from '../../core/auth/auth-store';
import { LoginRequest, RegisterRequest } from '../../core/models/api.models';

export type { AuthDialogMode };


const EMPTY_LOGIN: LoginRequest = { email: '', password: '' };
const EMPTY_REGISTER: RegisterRequest = { name: '', email: '', password: '' };

/** Same rules as the API (BuyKo.Api/Contracts/AuthRequests.cs). */
const PASSWORD_RULE = /^(?=.*\p{L})(?=.*\d).+$/u;

/** Modal for sign-in, registration and the signed-in user's profile (native <dialog>). Open it via AuthDialogService. */
@Component({
  selector: 'app-auth-dialog',
  imports: [FormField],
  templateUrl: './auth-dialog.html',
  styleUrl: './auth-dialog.css',
})
export class AuthDialog implements AuthDialogHost {
  protected readonly auth = inject(AuthStore);
  private readonly dialogService = inject(AuthDialogService);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  protected readonly mode = signal<AuthDialogMode>('login');

  protected readonly loginModel = signal<LoginRequest>({ ...EMPTY_LOGIN });
  protected readonly loginForm = form(this.loginModel, (f) => {
    required(f.email, { message: 'Вкажіть email' });
    email(f.email, { message: 'Некоректний email' });
    required(f.password, { message: 'Вкажіть пароль' });
  });

  protected readonly registerModel = signal<RegisterRequest>({ ...EMPTY_REGISTER });
  protected readonly registerForm = form(this.registerModel, (f) => {
    required(f.name, { message: "Вкажіть ім'я" });
    minLength(f.name, 2, { message: "Ім'я має містити щонайменше 2 символи" });
    maxLength(f.name, 50, { message: "Ім'я має містити не більше 50 символів" });
    required(f.email, { message: 'Вкажіть email' });
    email(f.email, { message: 'Некоректний email' });
    required(f.password, { message: 'Вкажіть пароль' });
    minLength(f.password, 8, { message: 'Пароль має містити щонайменше 8 символів' });
    maxLength(f.password, 100, { message: 'Пароль має містити не більше 100 символів' });
    pattern(f.password, PASSWORD_RULE, { message: 'Пароль має містити хоча б одну літеру й одну цифру' });
  });

  constructor() {
    this.dialogService.attach(this);
  }

  open(mode: AuthDialogMode = 'login'): void {
    this.switchTo(mode);
    const dialog = this.dialog().nativeElement;
    if (!dialog.open) {
      dialog.showModal();
    }
  }

  close(): void {
    this.dialog().nativeElement.close();
  }

  /** The <dialog> closed (button, backdrop, Escape or after signing in). */
  protected onClosed(): void {
    this.dialogService.closed(this.auth.user() !== null);
  }

  protected switchTo(mode: AuthDialogMode): void {
    this.mode.set(mode);
    this.loginForm().reset({ ...EMPTY_LOGIN });
    this.registerForm().reset({ ...EMPTY_REGISTER });
  }

  /** A click on the dialog element itself (not its panel) is a click on the backdrop. */
  protected onDialogClick(event: MouseEvent): void {
    if (event.target === this.dialog().nativeElement) {
      this.close();
    }
  }

  /** First error of a field, shown once the user has touched it (or tried to submit). */
  protected fieldError(field: FieldTree<string>): string | undefined {
    const state = field();
    return state.touched() && state.invalid() ? state.errors()[0]?.message : undefined;
  }

  protected async submitLogin(event: Event): Promise<void> {
    event.preventDefault();
    this.loginForm().markAsTouched();
    await submit(this.loginForm, {
      action: async () => {
        try {
          await this.auth.login(this.loginModel());
          this.close();
          return undefined;
        } catch (error) {
          return { kind: 'server', message: errorMessage(error, 'Не вдалося увійти. Спробуйте ще раз.') };
        }
      },
    });
  }

  protected async submitRegister(event: Event): Promise<void> {
    event.preventDefault();
    this.registerForm().markAsTouched();
    await submit(this.registerForm, {
      action: async () => {
        try {
          await this.auth.register(this.registerModel());
          this.close();
          return undefined;
        } catch (error) {
          return this.registerErrors(error);
        }
      },
    });
  }

  protected async logout(): Promise<void> {
    await this.auth.logout();
    this.close();
  }

  /** Maps API errors to form errors: 409 → email, 400 → per field, anything else → whole form. */
  private registerErrors(error: unknown): ValidationError.WithOptionalFieldTree[] {
    const problem = problemOf(error);
    const status = error instanceof HttpErrorResponse ? error.status : undefined;
    const fields: Record<string, FieldTree<string>> = {
      name: this.registerForm.name,
      email: this.registerForm.email,
      password: this.registerForm.password,
    };

    if (status === 409) {
      return [{ kind: 'server', fieldTree: fields['email'], message: problem?.title ?? 'Email уже зайнятий' }];
    }

    const fieldErrors = Object.entries(problem?.errors ?? {})
      .filter(([key, messages]) => key in fields && messages.length > 0)
      .map(([key, messages]) => ({ kind: 'server', fieldTree: fields[key], message: messages[0] }));

    return fieldErrors.length > 0
      ? fieldErrors
      : [{ kind: 'server', message: errorMessage(error, 'Не вдалося зареєструватися. Спробуйте ще раз.') }];
  }
}
