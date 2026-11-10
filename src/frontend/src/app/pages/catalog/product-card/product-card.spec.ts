import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CartStore } from '../../../core/cart/cart-store';
import { ProductListItem } from '../../../core/models/api.models';
import { ProductCard } from './product-card';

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

describe('ProductCard', () => {
  let fixture: ComponentFixture<ProductCard>;
  let root: HTMLElement;

  const click = async (selector: string) => {
    root.querySelector<HTMLButtonElement>(selector)!.click();
    await fixture.whenStable();
  };

  beforeEach(async () => {
    localStorage.clear();
    TestBed.configureTestingModule({ imports: [ProductCard], providers: [provideRouter([])] });
    fixture = TestBed.createComponent(ProductCard);
    fixture.componentRef.setInput('product', PRODUCT);
    root = fixture.nativeElement;
    await fixture.whenStable();
  });

  it('links to the product page', () => {
    expect(root.querySelector('a.card__link')?.getAttribute('href')).toBe('/product/1');
  });

  it('counts every click even when several arrive before the next render', async () => {
    const cart = TestBed.inject(CartStore);
    await click('.card__add');

    const plus = root.querySelector<HTMLButtonElement>('[aria-label="Збільшити кількість"]')!;
    plus.click();
    plus.click();
    plus.click();

    expect(cart.quantityOf(1)).toBe(4);
  });

  it('adds to the cart, then lets the quantity be changed or removed', async () => {
    const cart = TestBed.inject(CartStore);

    await click('.card__add');
    expect(cart.quantityOf(1)).toBe(1);
    expect(root.querySelector('.card__in-cart')?.textContent).toContain('У кошику');

    await click('[aria-label="Збільшити кількість"]');
    expect(cart.quantityOf(1)).toBe(2);

    await click('[aria-label="Зменшити кількість"]');
    await click('[aria-label="Зменшити кількість"]');
    expect(cart.quantityOf(1)).toBe(0);
    expect(root.querySelector('.card__add')).toBeTruthy();
  });
});
