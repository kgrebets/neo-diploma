import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Category } from '../../../core/models/api.models';
import { CategoryGrid } from './category-grid';

const CATEGORIES: Category[] = [
  { id: 1, slug: 'cat-food', name: 'Корм для котів', imageUrl: '/images/categories/cat-food.svg', productCount: 4 },
  { id: 2, slug: 'dog-food', name: 'Корм для собак', imageUrl: '/images/categories/dog-food.svg', productCount: 4 },
];

describe('CategoryGrid', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [CategoryGrid],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('renders a catalog link for every category from the API', async () => {
    const fixture = TestBed.createComponent(CategoryGrid);
    fixture.detectChanges();

    http.expectOne('/api/v1/categories').flush(CATEGORIES);
    await fixture.whenStable();

    const links = Array.from(fixture.nativeElement.querySelectorAll('a.cat-card')) as HTMLAnchorElement[];
    expect(links.map((link) => link.textContent?.trim())).toEqual(['Корм для котів', 'Корм для собак']);
    expect(links[0].getAttribute('href')).toBe('/catalog?category=cat-food');
  });

  it('shows an error with a retry button when the API fails', async () => {
    const fixture = TestBed.createComponent(CategoryGrid);
    fixture.detectChanges();

    http.expectOne('/api/v1/categories').flush(null, { status: 500, statusText: 'Server Error' });
    await fixture.whenStable();

    const alert = fixture.nativeElement.querySelector('[role="alert"]') as HTMLElement | null;
    expect(alert?.textContent).toContain('Не вдалося завантажити категорії');
    expect(alert?.querySelector('button')?.textContent).toContain('Спробувати ще');
  });
});
