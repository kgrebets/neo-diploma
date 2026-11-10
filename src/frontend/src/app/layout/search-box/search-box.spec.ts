import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Suggestions } from '../../core/models/api.models';
import { SearchBox, SUGGEST_DEBOUNCE_MS } from './search-box';

const SUGGESTIONS: Suggestions = {
  categories: [{ id: 1, slug: 'cat-food', name: 'Корм для котів' }],
  products: [
    { id: 1, name: 'Royal Canin Indoor 27, 2 кг', brand: 'Royal Canin', imageUrl: '/x.svg', minPrice: 598 },
  ],
};

describe('SearchBox', () => {
  let fixture: ComponentFixture<SearchBox>;
  let http: HttpTestingController;
  let input: HTMLInputElement;

  const isSuggestRequest = (url: string) => url === '/api/v1/autocomplete';

  function type(text: string): void {
    input.value = text;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges(); // pushes the new query into the debounce pipeline
  }

  function wait(ms: number): void {
    vi.advanceTimersByTime(ms);
    fixture.detectChanges(); // lets the resource react to the debounced query
  }

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      imports: [SearchBox],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(SearchBox);
    fixture.detectChanges();
    input = fixture.nativeElement.querySelector('input');
  });

  afterEach(() => {
    vi.useRealTimers();
    http.verify();
  });

  it('does not ask for suggestions below 3 characters', () => {
    type('ro');
    wait(SUGGEST_DEBOUNCE_MS * 2);

    http.expectNone((req) => isSuggestRequest(req.url));
  });

  it('waits for the debounce pause, then sends one request for the latest text', () => {
    type('roy');
    wait(SUGGEST_DEBOUNCE_MS - 50);
    type('roya');
    wait(SUGGEST_DEBOUNCE_MS - 50);
    http.expectNone((req) => isSuggestRequest(req.url));

    wait(50);
    const request = http.expectOne((req) => isSuggestRequest(req.url));
    expect(request.request.params.get('q')).toBe('roya');
    expect(request.request.params.get('limit')).toBe('7');
    request.flush(SUGGESTIONS);
  });

  it('renders suggestions and opens the category picked with the keyboard', async () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    type('кор');
    wait(SUGGEST_DEBOUNCE_MS);
    http.expectOne((req) => isSuggestRequest(req.url)).flush(SUGGESTIONS);
    vi.useRealTimers();
    await fixture.whenStable();

    const options = Array.from(fixture.nativeElement.querySelectorAll('[role="option"]')) as HTMLElement[];
    const cell = (option: HTMLElement, selector: string) =>
      option.querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim();
    expect(options.map((o) => [cell(o, '.suggestions__name'), cell(o, '.suggestions__meta')])).toEqual([
      ['Корм для котів', 'Категорія'],
      ['Royal Canin Indoor 27, 2 кг', 'від 598 ₴'],
    ]);

    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown' }));
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));

    expect(navigate).toHaveBeenCalledWith(['/catalog'], { queryParams: { category: 'cat-food' } });
  });
});
