import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AuthStore } from '../../core/auth/auth-store';
import { User } from '../../core/models/api.models';
import { AuthDialog } from './auth-dialog';

const USER: User = { id: 1, email: 'kostya@gmail.com', name: 'Костя' };

describe('AuthDialog', () => {
  let fixture: ComponentFixture<AuthDialog>;
  let http: HttpTestingController;
  let root: HTMLElement;

  function fill(id: string, value: string): void {
    const input = root.querySelector<HTMLInputElement>(`#${id}`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  async function submit(): Promise<void> {
    root.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  }

  beforeEach(async () => {
    // jsdom has no modal dialog support; emulate the open/close state.
    HTMLDialogElement.prototype.showModal ??= function (this: HTMLDialogElement) {
      this.setAttribute('open', '');
    };
    HTMLDialogElement.prototype.close ??= function (this: HTMLDialogElement) {
      this.removeAttribute('open');
    };

    TestBed.configureTestingModule({
      imports: [AuthDialog],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(AuthDialog);
    root = fixture.nativeElement;
    fixture.detectChanges();
    http.expectOne('/api/v1/auth/me').flush(null, { status: 401, statusText: 'Unauthorized' });
    fixture.componentInstance.open('login');
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it('shows field errors instead of sending an empty form', async () => {
    await submit();

    expect(root.textContent).toContain('Вкажіть email');
    expect(root.textContent).toContain('Вкажіть пароль');
    http.expectNone('/api/v1/auth/login');
  });

  it('signs in, stores the user and closes', async () => {
    fill('login-email', 'kostya@gmail.com');
    fill('login-password', 'Qwerty123');
    const submitting = submit();

    const request = http.expectOne('/api/v1/auth/login');
    expect(request.request.body).toEqual({ email: 'kostya@gmail.com', password: 'Qwerty123' });
    request.flush(USER);
    await submitting;

    expect(TestBed.inject(AuthStore).user()).toEqual(USER);
    expect(root.querySelector('dialog')?.hasAttribute('open')).toBe(false);
  });

  it('shows the server message on wrong credentials', async () => {
    fill('login-email', 'kostya@gmail.com');
    fill('login-password', 'wrong-pass1');
    const submitting = submit();

    http
      .expectOne('/api/v1/auth/login')
      .flush({ title: 'Невірний email або пароль', status: 401 }, { status: 401, statusText: 'Unauthorized' });
    await submitting;
    await fixture.whenStable();

    expect(root.querySelector('[role="alert"]')?.textContent).toContain('Невірний email або пароль');
  });

  it('attaches "email taken" from the API to the email field on registration', async () => {
    root.querySelectorAll<HTMLButtonElement>('.switch__option')[1].click();
    await fixture.whenStable();
    fill('register-name', 'Костя');
    fill('register-email', 'kostya@gmail.com');
    fill('register-password', 'Qwerty123');
    const submitting = submit();

    const request = http.expectOne('/api/v1/auth/register');
    expect(request.request.body).toEqual({ name: 'Костя', email: 'kostya@gmail.com', password: 'Qwerty123' });
    request.flush(
      { title: 'Користувач з таким email уже існує', status: 409 },
      { status: 409, statusText: 'Conflict' },
    );
    await submitting;
    await fixture.whenStable();

    expect(root.querySelector('#register-email-error')?.textContent).toContain('Користувач з таким email уже існує');
  });
});
