import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Category, PagedResult, ProductListItem } from '../../core/models/api.models';
import { Catalog } from './catalog';

const CATEGORIES: Category[] = [
  { id: 1, slug: 'cat-food', name: 'Корм для котів', imageUrl: '/images/categories/cat-food.svg', productCount: 1 },
];

const PRODUCT: ProductListItem = {
  id: 1,
  name: 'Royal Canin Indoor 27, сухий корм для котів, 2 кг',
  brand: 'Royal Canin',
  categorySlug: 'cat-food',
  imageUrl: '/images/categories/cat-food.svg',
  packSize: { value: 2, unit: 'kg' },
  minPrice: 598,
  offersCount: 3,
};

function page(items: ProductListItem[], totalCount = items.length): PagedResult<ProductListItem> {
  return { items, page: 1, limit: 20, totalCount };
}

describe('Catalog', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [Catalog],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('requests products for the category from the URL and renders them', async () => {
    const fixture = TestBed.createComponent(Catalog);
    fixture.componentRef.setInput('category', 'cat-food');
    fixture.detectChanges();

    http.expectOne('/api/v1/categories').flush(CATEGORIES);
    const request = http.expectOne((req) => req.url === '/api/v1/products');
    expect(request.request.params.get('category')).toBe('cat-food');
    expect(request.request.params.get('page')).toBe('1');
    expect(request.request.params.has('q')).toBe(false);
    request.flush(page([PRODUCT]));
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Корм для котів');
    expect(text).toContain('Знайдено 1 товар');
    expect(text.replace(/\s/g, ' ')).toContain('від 598 ₴');
    expect(text).toContain('у 3 магазинах');
  });

  it('shows the empty state when nothing matches the search', async () => {
    const fixture = TestBed.createComponent(Catalog);
    fixture.componentRef.setInput('q', 'unknown');
    fixture.detectChanges();

    http.expectOne('/api/v1/categories').flush(CATEGORIES);
    const request = http.expectOne((req) => req.url === '/api/v1/products');
    expect(request.request.params.get('q')).toBe('unknown');
    request.flush(page([]));
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Результати пошуку: «unknown»');
    expect(text).toContain('Нічого не знайдено');
  });
});
