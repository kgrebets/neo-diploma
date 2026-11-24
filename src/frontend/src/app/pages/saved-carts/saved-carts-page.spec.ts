import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthDialogService } from '../../core/auth/auth-dialog-service';
import { CartStore } from '../../core/cart/cart-store';
import { SavedCart, User } from '../../core/models/api.models';
import { ToastService } from '../../core/toast/toast-service';
import { formatDateTimeWithYear } from '../../shared/format/date-time';
import { SavedCartsPage } from './saved-carts-page';

const USER: User = { id: 1, email: 'kostya@gmail.com', name: 'Костя' };

const CARTS: SavedCart[] = [
  {
    id: 8,
    createdAt: '2026-11-24T18:45:00Z',
    items: [
      {
        productId: 1,
        name: 'Royal Canin Indoor 27, 2 кг',
        imageUrl: '/images/1/1.webp',
        quantity: 2,
      },
      {
        productId: 6,
        name: 'Brit Premium Adult M, 3 кг',
        imageUrl: '/images/categories/dog-food.svg',
        quantity: 1,
      },
    ],
  },
  { id: 3, createdAt: '2026-11-20T09:05:00Z', items: [] },
];

const text = (element: Element | null | undefined) =>
  element?.textContent?.replace(/\s+/g, ' ').trim() ?? '';

describe('SavedCartsPage', () => {
  let fixture: ComponentFixture<SavedCartsPage>;
  let http: HttpTestingController;
  let root: HTMLElement;

  const titles = () => Array.from(root.querySelectorAll('.card__title time')).map((el) => text(el));
  const cards = () => Array.from(root.querySelectorAll('app-saved-cart-card'));
  const buttonIn = (card: Element, label: string) =>
    Array.from(card.querySelectorAll('button')).find((button) => text(button) === label)!;

  async function open(user: User | null): Promise<void> {
    fixture = TestBed.createComponent(SavedCartsPage);
    root = fixture.nativeElement;
    fixture.detectChanges();
    const session = http.expectOne('/api/v1/auth/me');
    if (user) {
      session.flush(user);
      // The list request is now in flight; whenStable() would wait for it, so only let the resource send it.
      TestBed.tick();
    } else {
      session.flush(null, { status: 401, statusText: 'Unauthorized' });
      await fixture.whenStable();
    }
  }

  async function openWithCarts(): Promise<void> {
    await open(USER);
    http.expectOne('/api/v1/saved-carts').flush(CARTS);
    await fixture.whenStable();
  }

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [SavedCartsPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('asks a guest to sign in and does not request the list', async () => {
    await open(null);
    const dialog = vi.spyOn(TestBed.inject(AuthDialogService), 'open').mockResolvedValue(false);

    expect(text(root.querySelector('.message__title'))).toBe(
      'Увійдіть, щоб бачити збережені кошики',
    );
    root.querySelector<HTMLButtonElement>('.message .bk-btn-primary')!.click();
    expect(dialog).toHaveBeenCalledWith('login');
    http.expectNone('/api/v1/saved-carts');
  });

  it('lists saved carts newest first, titled by date and time, without prices', async () => {
    await openWithCarts();

    expect(titles()).toEqual(CARTS.map((cart) => formatDateTimeWithYear(cart.createdAt)));
    const [first, second] = cards();
    expect(text(first.querySelector('.card__count'))).toBe('2 товари');
    expect(
      Array.from(first.querySelectorAll('.item')).map((item) => [
        text(item.querySelector('.item__name')),
        text(item.querySelector('.item__qty')),
      ]),
    ).toEqual([
      ['Royal Canin Indoor 27, 2 кг', '× 2'],
      ['Brit Premium Adult M, 3 кг', '× 1'],
    ]);
    expect(text(root)).not.toContain('₴');
    expect(text(second.querySelector('.card__note'))).toBe(
      'Товарів із цього кошика більше немає в каталозі.',
    );
    expect(second.querySelector('.bk-btn-primary')).toBeNull(); // nothing to add
  });

  it('shows the empty state', async () => {
    await open(USER);
    http.expectOne('/api/v1/saved-carts').flush([]);
    await fixture.whenStable();

    expect(text(root.querySelector('.message__title'))).toBe('Збережених кошиків поки немає');
  });

  it('adds a saved cart to the current one (quantities add up) and opens the cart page', async () => {
    const cart = TestBed.inject(CartStore);
    cart.add(1, 1);
    cart.add(9, 4);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    await openWithCarts();

    buttonIn(cards()[0], 'Додати в кошик').click();

    expect(cart.lines()).toEqual([
      { productId: 1, quantity: 3 },
      { productId: 9, quantity: 4 },
      { productId: 6, quantity: 1 },
    ]);
    expect(navigate).toHaveBeenCalledWith(['/cart']);
    expect(TestBed.inject(ToastService).toast()?.text).toBe('Товари додано до кошика');
  });

  it('deletes a cart only after the confirmation', async () => {
    await openWithCarts();
    const card = cards()[0];

    buttonIn(card, 'Видалити').click();
    await fixture.whenStable();
    expect(text(card.querySelector('.card__confirm'))).toBe('Видалити цей кошик назавжди?');
    http.expectNone('/api/v1/saved-carts/8');

    buttonIn(card, 'Так, видалити').click();
    const request = http.expectOne('/api/v1/saved-carts/8');
    expect(request.request.method).toBe('DELETE');
    request.flush(null, { status: 204, statusText: 'No Content' });
    await fixture.whenStable();

    expect(cards()).toHaveLength(1);
    expect(TestBed.inject(ToastService).toast()?.text).toBe('Кошик видалено');
  });

  it('keeps the cart and explains when deleting fails', async () => {
    await openWithCarts();
    const card = cards()[0];
    buttonIn(card, 'Видалити').click();
    await fixture.whenStable();

    buttonIn(card, 'Так, видалити').click();
    http
      .expectOne('/api/v1/saved-carts/8')
      .flush(null, { status: 500, statusText: 'Server Error' });
    await fixture.whenStable();

    expect(cards()).toHaveLength(2);
    expect(TestBed.inject(ToastService).toast()?.text).toBe(
      'Не вдалося видалити кошик. Спробуйте ще раз.',
    );
  });
});
