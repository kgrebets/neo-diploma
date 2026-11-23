import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CART_STRATEGY_STORAGE_KEY, CartStore } from '../../core/cart/cart-store';
import { CartOptimization } from '../../core/models/api.models';
import { ToastService } from '../../core/toast/toast-service';
import { CartPage, RECALCULATE_DEBOUNCE_MS } from './cart-page';

const offer = (storeId: number, price: number, inStock = true) => ({
  storeId,
  storeName: `Магазин ${'ABC'[storeId - 1]}`,
  price,
  inStock,
  url: `https://store-${storeId}.example/p`,
});

/** Products 1 (A 689, B 642, C 598) and 6 (A 579, B 612); product 4 is sold nowhere. */
const RESULT: CartOptimization = {
  currency: 'UAH',
  items: [
    { productId: 1, name: 'Royal Canin Indoor 27, 2 кг', categoryName: 'Корм для котів', imageUrl: '/x.svg', packSize: { value: 2, unit: 'kg' }, quantity: 1, offers: [offer(1, 689), offer(2, 642), offer(3, 598)] },
    { productId: 6, name: 'Brit Premium Adult M, 3 кг', categoryName: 'Корм для собак', imageUrl: '/x.svg', packSize: { value: 3, unit: 'kg' }, quantity: 1, offers: [offer(1, 579), offer(2, 612)] },
  ],
  plans: [
    {
      strategy: 'minTotalPrice',
      total: 1177,
      storesCount: 2,
      stores: [
        { storeId: 3, storeName: 'Магазин C', websiteUrl: 'https://store-c.example', subtotal: 598, units: 1, lines: [{ productId: 1, quantity: 1, unitPrice: 598, lineTotal: 598, url: 'https://store-c.example/p/1' }] },
        { storeId: 1, storeName: 'Магазин A', websiteUrl: 'https://store-a.example', subtotal: 579, units: 1, lines: [{ productId: 6, quantity: 1, unitPrice: 579, lineTotal: 579, url: 'https://store-a.example/p/6' }] },
      ],
    },
    {
      strategy: 'minStores',
      total: 1254,
      storesCount: 1,
      stores: [
        {
          storeId: 2,
          storeName: 'Магазин B',
          websiteUrl: 'https://store-b.example',
          subtotal: 1254,
          units: 2,
          lines: [
            { productId: 1, quantity: 1, unitPrice: 642, lineTotal: 642, url: 'https://store-b.example/p/1' },
            { productId: 6, quantity: 1, unitPrice: 612, lineTotal: 612, url: 'https://store-b.example/p/6' },
          ],
        },
      ],
    },
  ],
  maxTotal: 1301,
  bestSingleStoreTotal: 1254,
  unavailable: [{ productId: 4, name: 'Whiskas, 85 г', imageUrl: '/x.svg', quantity: 1, reason: 'noOffers' }],
};

const text = (element: Element | null | undefined) => element?.textContent?.replace(/\s+/g, ' ').trim() ?? '';

describe('CartPage', () => {
  let fixture: ComponentFixture<CartPage>;
  let http: HttpTestingController;
  let cart: CartStore;
  let root: HTMLElement;

  const optimizeRequest = (): TestRequest => http.expectOne((req) => req.url === '/api/v1/optimize');
  const groupNames = () => Array.from(root.querySelectorAll('.group__name')).map((el) => text(el));

  function createPage(): void {
    fixture = TestBed.createComponent(CartPage);
    root = fixture.nativeElement;
    fixture.detectChanges();
  }

  async function openWithDemoCart(): Promise<void> {
    cart.add(1);
    cart.add(6);
    cart.add(4);
    createPage();
    optimizeRequest().flush(RESULT);
    await fixture.whenStable();
  }

  beforeEach(() => {
    // rxjs debounceTime runs on setInterval and checks Date.now(): fake both, so recalculation happens only
    // when a test advances time. setTimeout stays real, so Angular's change detection and whenStable() work.
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval', 'Date'] });
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [CartPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    cart = TestBed.inject(CartStore);
  });

  afterEach(() => {
    vi.useRealTimers();
    http.verify();
  });

  it('shows the empty state without calling the API', async () => {
    createPage();
    await fixture.whenStable();

    expect(text(root.querySelector('.empty__title'))).toBe('У кошику поки порожньо');
    http.expectNone((req) => req.url === '/api/v1/optimize');
  });

  it('sends the cart and shows the cheapest plan grouped by store', async () => {
    cart.add(1);
    cart.add(6, 2);
    createPage();

    const request = optimizeRequest();
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ items: [{ productId: 1, quantity: 1 }, { productId: 6, quantity: 2 }] });
    request.flush(RESULT);
    await fixture.whenStable();

    expect(groupNames()).toEqual(['Магазин C', 'Магазин A']);
    expect(text(root.querySelector('.line__others'))).toBe('В інших: Магазин A — 689 ₴ · Магазин B — 642 ₴');
    expect(text(root.querySelector('.total b'))).toBe('1 177 ₴');
    expect(root.querySelector('.rows__save')).toBeNull();
    expect(text(root.querySelector('.summary .bk-btn-primary'))).toBe('Відкрити 2 товари в магазинах ↗');
  });

  it('opens every product of the plan in a new tab with one click', async () => {
    await openWithDemoCart();
    const open = vi.spyOn(window, 'open').mockImplementation(() => ({ opener: window }) as unknown as Window);

    root.querySelector<HTMLButtonElement>('.summary .bk-btn-primary')!.click();

    expect(open.mock.calls).toEqual([
      ['https://store-c.example/p/1', '_blank'],
      ['https://store-a.example/p/6', '_blank'],
    ]);
    expect(TestBed.inject(ToastService).toast()).toBeNull();
    open.mockRestore();
  });

  it('says how many tabs the browser blocked', async () => {
    await openWithDemoCart();
    let calls = 0;
    const open = vi.spyOn(window, 'open').mockImplementation(() => (calls++ === 0 ? ({ opener: window } as unknown as Window) : null));

    root.querySelector<HTMLButtonElement>('.summary .bk-btn-primary')!.click();

    expect(TestBed.inject(ToastService).toast()?.text).toContain('Браузер відкрив 1 з 2 вкладок');
    open.mockRestore();
  });

  it('switches to the fewest-stores plan and remembers the choice', async () => {
    await openWithDemoCart();
    const options = root.querySelectorAll<HTMLLabelElement>('.option');
    expect(text(options[1].querySelector('.option__title'))).toBe('Все в одному магазині');
    expect(text(options[1].querySelector('.option__note'))).toBe('+77 ₴ (+6,5%) до мінімальної суми');

    options[1].querySelector<HTMLInputElement>('input')!.click();
    await fixture.whenStable();

    expect(groupNames()).toEqual(['Магазин B']);
    expect(localStorage.getItem(CART_STRATEGY_STORAGE_KEY)).toBe('minStores');
  });

  it('lists products nobody sells and lets them be removed', async () => {
    await openWithDemoCart();

    const unavailable = root.querySelector('.unavailable');
    expect(text(unavailable)).toContain('Whiskas, 85 г');

    unavailable!.querySelector<HTMLButtonElement>('.unavailable__remove')!.click();
    await fixture.whenStable();

    expect(cart.quantityOf(4)).toBe(0);
    expect(root.querySelector('.unavailable')).toBeNull();
    vi.advanceTimersByTime(RECALCULATE_DEBOUNCE_MS);
    fixture.detectChanges();
    expect(optimizeRequest().request.body.items).toEqual([
      { productId: 1, quantity: 1 },
      { productId: 6, quantity: 1 },
    ]);
  });

  it('recalculates once after quantity changes settle', async () => {
    await openWithDemoCart();

    const plus = root.querySelector<HTMLButtonElement>('app-cart-line [aria-label="Збільшити кількість"]')!;
    plus.click();
    fixture.detectChanges();
    plus.click();
    fixture.detectChanges();
    vi.advanceTimersByTime(RECALCULATE_DEBOUNCE_MS - 50);
    fixture.detectChanges();
    http.expectNone((req) => req.url === '/api/v1/optimize');

    vi.advanceTimersByTime(50);
    fixture.detectChanges();
    const request = optimizeRequest();
    expect(request.request.body.items[0]).toEqual({ productId: 1, quantity: 3 });
    request.flush(RESULT);
  });

  it('removes a line with an undo in the toast', async () => {
    await openWithDemoCart();

    root.querySelector<HTMLButtonElement>('.line__remove')!.click();
    await fixture.whenStable();
    expect(cart.quantityOf(1)).toBe(0);
    expect(groupNames()).toEqual(['Магазин A']);

    const toast = TestBed.inject(ToastService).toast();
    expect(toast?.text).toBe('Видалено: Royal Canin Indoor 27, 2 кг');
    toast?.action?.run();
    expect(cart.quantityOf(1)).toBe(1);
  });
});
