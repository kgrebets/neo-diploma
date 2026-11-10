import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { debounceTime, distinctUntilChanged, filter, map } from 'rxjs';
import { SearchApi, SUGGEST_MIN_CHARS } from '../../core/api/search-api';
import { Suggestions } from '../../core/models/api.models';
import { UahPipe } from '../../shared/format/uah.pipe';

/** Pause after the last keystroke before asking the API for suggestions. */
export const SUGGEST_DEBOUNCE_MS = 300;

interface CategoryOption {
  kind: 'category';
  key: string;
  label: string;
  slug: string;
}

interface ProductOption {
  kind: 'product';
  id: number;
  key: string;
  label: string;
  minPrice: number | null;
}

type SearchOption = CategoryOption | ProductOption;

/**
 * Header search with suggestions (accessible combobox): from 3 characters, debounced.
 * Enter searches the catalog; picking a suggestion opens its category or the product page.
 */
@Component({
  selector: 'app-search-box',
  imports: [UahPipe],
  templateUrl: './search-box.html',
  styleUrl: './search-box.css',
})
export class SearchBox {
  private readonly router = inject(Router);

  protected readonly query = signal('');
  protected readonly open = signal(false);
  protected readonly activeIndex = signal(-1);

  private readonly debouncedQuery = toSignal(
    toObservable(this.query).pipe(
      map((q) => q.trim()),
      debounceTime(SUGGEST_DEBOUNCE_MS),
      distinctUntilChanged(),
    ),
    { initialValue: '' },
  );

  private readonly suggestions = inject(SearchApi).suggestions(() => {
    const q = this.debouncedQuery();
    return this.open() && q.length >= SUGGEST_MIN_CHARS ? q : undefined;
  });

  /** Last loaded suggestions: kept while the next request is in flight, so the list does not flicker. */
  private readonly lastSuggestions = linkedSignal<Suggestions | undefined, Suggestions | undefined>({
    source: () => (this.suggestions.hasValue() ? this.suggestions.value() : undefined),
    computation: (value, previous) => value ?? previous?.value,
  });

  protected readonly categoryOptions = computed<CategoryOption[]>(() =>
    (this.lastSuggestions()?.categories ?? []).map((c) => ({ kind: 'category', key: `c${c.id}`, label: c.name, slug: c.slug })),
  );

  protected readonly productOptions = computed<ProductOption[]>(() =>
    (this.lastSuggestions()?.products ?? []).map((p) => ({
      kind: 'product',
      id: p.id,
      key: `p${p.id}`,
      label: p.name,
      minPrice: p.minPrice,
    })),
  );

  private readonly options = computed<SearchOption[]>(() => [...this.categoryOptions(), ...this.productOptions()]);

  protected readonly expanded = computed(
    () => this.open() && this.query().trim().length >= SUGGEST_MIN_CHARS && this.lastSuggestions() !== undefined,
  );

  protected readonly hasOptions = computed(() => this.options().length > 0);

  constructor() {
    // Show the catalog's current query in the box and close the list after every navigation.
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        this.query.set(this.router.parseUrl(this.router.url).queryParamMap.get('q') ?? '');
        this.close();
      });
  }

  protected optionId(index: number): string {
    return `bk-suggestion-${index}`;
  }

  protected onInput(value: string): void {
    this.query.set(value);
    this.open.set(true);
    this.activeIndex.set(-1);
  }

  protected onKeydown(event: KeyboardEvent): void {
    const count = this.options().length;
    switch (event.key) {
      case 'ArrowDown':
        if (count > 0) {
          event.preventDefault();
          this.open.set(true);
          this.activeIndex.update((index) => (index + 1) % count);
        }
        break;
      case 'ArrowUp':
        if (count > 0) {
          event.preventDefault();
          this.activeIndex.update((index) => (index <= 0 ? count - 1 : index - 1));
        }
        break;
      case 'Enter': {
        const option = this.expanded() ? this.options()[this.activeIndex()] : undefined;
        if (option) {
          event.preventDefault();
          this.select(option);
        }
        break;
      }
      case 'Escape':
        if (this.expanded()) {
          event.preventDefault();
          this.close();
        }
        break;
    }
  }

  protected submit(event: Event): void {
    event.preventDefault();
    this.close();
    const q = this.query().trim();
    void this.router.navigate(['/catalog'], { queryParams: q ? { q } : {} });
  }

  protected select(option: SearchOption): void {
    this.close();
    if (option.kind === 'category') {
      void this.router.navigate(['/catalog'], { queryParams: { category: option.slug } });
    } else {
      void this.router.navigate(['/product', option.id]);
    }
  }

  protected close(): void {
    this.open.set(false);
    this.activeIndex.set(-1);
  }
}
