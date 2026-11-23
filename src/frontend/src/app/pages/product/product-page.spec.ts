import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CartStore } from '../../core/cart/cart-store';
import { ProductDetails, ProductListItem } from '../../core/models/api.models';
import { ProductPage } from './product-page';

const DETAILS: ProductDetails = {
  id: 1,
  name: 'Royal Canin Indoor 27, сухий корм для котів, 2 кг',
  brand: 'Royal Canin',
  category: { id: 1, slug: 'cat-food', name: 'Корм для котів' },
  imageUrl: '/images/categories/cat-food.svg',
  packSize: { value: 2, unit: 'kg' },
  description: 'Корм для котів, що живуть у приміщенні.',
  minPrice: 598,
  maxPrice: 642,
  unitPriceBase: 'kg',
  attributes: [{ name: 'Тип корму', value: 'Сухий' }],
  variants: [
    { id: 27, packSize: { value: 400, unit: 'g' }, minPrice: 185, isCurrent: false },
    { id: 1, packSize: { value: 2, unit: 'kg' }, minPrice: 598, isCurrent: true },
  ],
  offers: [
    { storeId: 3, storeName: 'Магазин C', price: 598, unitPrice: 299, oldPrice: 649, inStock: true, url: 'https://store-c.example/products/1', updatedAt: '2026-11-09T06:00:00+00:00', isBest: true },
    { storeId: 2, storeName: 'Магазин B', price: 642, unitPrice: 321, oldPrice: null, inStock: true, url: 'https://store-b.example/products/1', updatedAt: '2026-11-09T06:00:00+00:00', isBest: false },
  ],
};

const SIMILAR: ProductListItem[] = [
  { id: 2, name: 'Purina Pro Plan Sterilised, 1,5 кг', brand: 'Purina Pro Plan', categorySlug: 'cat-food', imageUrl: '/x.svg', packSize: { value: 1.5, unit: 'kg' }, minPrice: 519, offersCount: 3 },
];

/** Normalizes Intl's non-breaking spaces for readable assertions. */
const text = (element: Element | null) => element?.textContent?.replace(/\s+/g, ' ').trim() ?? '';

describe('ProductPage', () => {
  let fixture: ComponentFixture<ProductPage>;
  let http: HttpTestingController;
  let root: HTMLElement;

  async function open(id: string): Promise<void> {
    fixture.componentRef.setInput('id', id);
    fixture.detectChanges();
  }

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [ProductPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ProductPage);
    root = fixture.nativeElement;
  });

  afterEach(() => http.verify());

  it('shows the product, pack sizes, store comparison and alternatives', async () => {
    await open('1');
    http.expectOne('/api/v1/products/1').flush(DETAILS);
    http.expectOne('/api/v1/products/1/similar').flush(SIMILAR);
    await fixture.whenStable();

    expect(text(root.querySelector('h1'))).toBe(DETAILS.name);
    expect(text(root.querySelector('.crumbs'))).toContain('Корм для котів');
    expect(root.querySelector('a.variant')?.getAttribute('href')).toBe('/product/27');
    expect(text(root.querySelector('.buy__meta'))).toBe('Ціни від 598 ₴ до 642 ₴ · 299 ₴/кг');

    const rows = Array.from(root.querySelectorAll('tbody tr'));
    expect(rows.map((row) => text(row.querySelector('.store__name')))).toEqual(['Магазин C', 'Магазин B']);
    expect(text(rows[0])).toContain('Найвигідніше');
    expect(text(rows[1].querySelector('.price__diff'))).toBe('+44 ₴');

    expect(text(root.querySelector('.similar'))).toContain('Purina Pro Plan Sterilised');
  });

  it('keeps the product on screen with a progress bar while another pack size loads', async () => {
    await open('1');
    http.expectOne('/api/v1/products/1').flush(DETAILS);
    http.expectOne('/api/v1/products/1/similar').flush(SIMILAR);
    await fixture.whenStable();

    await open('27');
    expect(text(root.querySelector('h1'))).toBe(DETAILS.name);
    expect(root.querySelector('.switching')).not.toBeNull();
    expect(root.querySelector('.page')?.getAttribute('aria-busy')).toBe('true');

    http.expectOne('/api/v1/products/27').flush({ ...DETAILS, id: 27, name: 'Royal Canin Indoor 27, 400 г' });
    http.expectOne('/api/v1/products/27/similar').flush(SIMILAR);
    await fixture.whenStable();

    expect(text(root.querySelector('h1'))).toBe('Royal Canin Indoor 27, 400 г');
    expect(root.querySelector('.switching')).toBeNull();
  });

  it('adds the chosen quantity to the cart', async () => {
    await open('1');
    http.expectOne('/api/v1/products/1').flush(DETAILS);
    http.expectOne('/api/v1/products/1/similar').flush([]);
    await fixture.whenStable();

    root.querySelector<HTMLButtonElement>('app-buy-box [aria-label="Збільшити кількість"]')!.click();
    await fixture.whenStable();
    root.querySelector<HTMLButtonElement>('.buy__add')!.click();
    await fixture.whenStable();

    expect(TestBed.inject(CartStore).quantityOf(1)).toBe(2);
    expect(text(root.querySelector('.buy__status'))).toBe('У кошику: 2 шт.');
  });

  it('says the product is not found on 404', async () => {
    await open('999');
    http.expectOne('/api/v1/products/999').flush(null, { status: 404, statusText: 'Not Found' });
    http.expectOne('/api/v1/products/999/similar').flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect(text(root.querySelector('h1'))).toBe('Товар не знайдено');
  });
});
