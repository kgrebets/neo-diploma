import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthDialogService } from '../../core/auth/auth-dialog-service';
import { UserMenu } from './user-menu';

describe('UserMenu', () => {
  let fixture: ComponentFixture<UserMenu>;
  let root: HTMLElement;

  const toggle = () => root.querySelector<HTMLButtonElement>('.toggle')!;
  const menu = () => root.querySelector<HTMLElement>('.menu')!;
  const items = () => Array.from(root.querySelectorAll<HTMLElement>('.menu__item'));

  beforeEach(async () => {
    TestBed.configureTestingModule({ imports: [UserMenu], providers: [provideRouter([])] });
    fixture = TestBed.createComponent(UserMenu);
    fixture.componentRef.setInput('user', { id: 1, email: 'kostya@gmail.com', name: 'Костя' });
    root = fixture.nativeElement;
    document.body.appendChild(root);
    await fixture.whenStable();
  });

  afterEach(() => root.remove());

  it('opens a menu with profile details and saved carts', async () => {
    expect(toggle().getAttribute('aria-expanded')).toBe('false');
    expect(menu().hidden).toBe(true);

    toggle().click();
    await fixture.whenStable();

    expect(toggle().getAttribute('aria-expanded')).toBe('true');
    expect(menu().hidden).toBe(false);
    expect(items().map((item) => item.textContent?.trim())).toEqual([
      'Деталі профілю',
      'Збережені кошики',
    ]);
    expect(items()[1].getAttribute('href')).toBe('/saved-carts');
  });

  it('opens the profile dialog and closes the menu', async () => {
    const open = vi.spyOn(TestBed.inject(AuthDialogService), 'open').mockResolvedValue(true);
    toggle().click();
    await fixture.whenStable();

    items()[0].click();
    await fixture.whenStable();

    expect(open).toHaveBeenCalledWith('profile');
    expect(menu().hidden).toBe(true);
  });

  it('closes on Escape (focus back on the button) and on a click outside', async () => {
    toggle().click();
    await fixture.whenStable();
    items()[0].dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    await fixture.whenStable();
    expect(menu().hidden).toBe(true);
    expect(document.activeElement).toBe(toggle());

    toggle().click();
    await fixture.whenStable();
    document.body.click();
    await fixture.whenStable();
    expect(menu().hidden).toBe(true);
  });
});
