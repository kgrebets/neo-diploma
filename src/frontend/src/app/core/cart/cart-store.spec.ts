import { TestBed } from '@angular/core/testing';
import { CART_STORAGE_KEY, CartStore, MAX_CART_LINES, MAX_CART_QUANTITY } from './cart-store';

describe('CartStore', () => {
  beforeEach(() => localStorage.clear());

  const createStore = () => {
    TestBed.resetTestingModule();
    return TestBed.inject(CartStore);
  };

  it('adds products and increases quantity of an existing line', () => {
    const cart = createStore();

    cart.add(1);
    cart.add(1, 2);
    cart.add(5);

    expect(cart.lines()).toEqual([
      { productId: 1, quantity: 3 },
      { productId: 5, quantity: 1 },
    ]);
    expect(cart.count()).toBe(2);
    expect(cart.quantityOf(1)).toBe(3);
    expect(cart.quantityOf(42)).toBe(0);
  });

  it('removes a line when quantity drops to zero and caps the quantity', () => {
    const cart = createStore();
    cart.add(1, 2);
    cart.add(2, 500);

    cart.setQuantity(1, 0);

    expect(cart.lines()).toEqual([{ productId: 2, quantity: MAX_CART_QUANTITY }]);
  });

  it('keeps the cart in localStorage between app starts', () => {
    createStore().add(7, 2);

    expect(JSON.parse(localStorage.getItem(CART_STORAGE_KEY)!)).toEqual([{ productId: 7, quantity: 2 }]);
    expect(createStore().quantityOf(7)).toBe(2);
  });

  it('clears the cart and can restore it', () => {
    const cart = createStore();
    cart.add(1, 2);
    cart.add(3);

    const previous = cart.clear();
    expect(cart.count()).toBe(0);

    cart.replace(previous);
    expect(cart.lines()).toEqual([
      { productId: 1, quantity: 2 },
      { productId: 3, quantity: 1 },
    ]);
  });

  it('merges a saved cart: quantities add up, capped, new lines up to the limit', () => {
    const cart = createStore();
    cart.add(1, 2);
    cart.add(2, 98);

    const leftOut = cart.merge([
      { productId: 1, quantity: 3 },
      { productId: 2, quantity: 5 },
      { productId: 7, quantity: 1 },
    ]);

    expect(leftOut).toBe(0);
    expect(cart.lines()).toEqual([
      { productId: 1, quantity: 5 },
      { productId: 2, quantity: MAX_CART_QUANTITY },
      { productId: 7, quantity: 1 },
    ]);
    expect(JSON.parse(localStorage.getItem(CART_STORAGE_KEY) ?? '[]')).toHaveLength(3);

    const full = Array.from({ length: MAX_CART_LINES }, (_, i) => ({ productId: 100 + i, quantity: 1 }));
    expect(cart.merge(full)).toBe(3);
    expect(cart.count()).toBe(MAX_CART_LINES);
  });

  it('remembers the chosen purchase plan', () => {
    expect(createStore().strategy()).toBe('minTotalPrice');

    createStore().selectStrategy('minStores');

    expect(createStore().strategy()).toBe('minStores');
  });

  it('ignores corrupted or invalid stored data', () => {
    localStorage.setItem(CART_STORAGE_KEY, '[{"productId":1,"quantity":2},{"productId":-3,"quantity":1},"x"]');
    expect(createStore().lines()).toEqual([{ productId: 1, quantity: 2 }]);

    localStorage.setItem(CART_STORAGE_KEY, '{not json');
    expect(createStore().lines()).toEqual([]);
  });
});
