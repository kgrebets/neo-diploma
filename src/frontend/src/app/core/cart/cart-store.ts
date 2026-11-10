import { computed, Service, signal } from '@angular/core';

/** A cart line: only what and how many. Prices are always computed by the server at request time. */
export interface CartItem {
  productId: number;
  quantity: number;
}

export const CART_STORAGE_KEY = 'buyko.cart.v1';
export const MAX_CART_QUANTITY = 99;

/**
 * Guest cart kept in localStorage (docs/architecture.md). A server-side cart for signed-in users
 * and the cart page with optimization come later (docs/roadmap.md, M2/M4).
 */
@Service()
export class CartStore {
  private readonly items = signal<CartItem[]>(readStoredCart());

  readonly lines = this.items.asReadonly();

  /** Number of different products (cart lines); shown on the header badge. */
  readonly count = computed(() => this.items().length);

  quantityOf(productId: number): number {
    return this.items().find((item) => item.productId === productId)?.quantity ?? 0;
  }

  /** Adds `quantity` packs (on top of what is already in the cart), up to the maximum. */
  add(productId: number, quantity = 1): void {
    this.setQuantity(productId, this.quantityOf(productId) + quantity);
  }

  /** Sets the exact quantity; 0 or less removes the product. */
  setQuantity(productId: number, quantity: number): void {
    const clamped = Math.min(Math.floor(quantity), MAX_CART_QUANTITY);
    const others = this.items().filter((item) => item.productId !== productId);
    const existingIndex = this.items().findIndex((item) => item.productId === productId);

    if (clamped <= 0) {
      this.save(others);
    } else if (existingIndex === -1) {
      this.save([...others, { productId, quantity: clamped }]);
    } else {
      this.save(this.items().map((item) => (item.productId === productId ? { productId, quantity: clamped } : item)));
    }
  }

  remove(productId: number): void {
    this.setQuantity(productId, 0);
  }

  private save(items: CartItem[]): void {
    this.items.set(items);
    try {
      localStorage.setItem(CART_STORAGE_KEY, JSON.stringify(items));
    } catch {
      // Storage can be unavailable (private mode, quota); the cart still works for this page session.
    }
  }
}

/** Reads the stored cart, dropping anything malformed instead of failing. */
function readStoredCart(): CartItem[] {
  try {
    const parsed: unknown = JSON.parse(localStorage.getItem(CART_STORAGE_KEY) ?? '[]');
    if (!Array.isArray(parsed)) {
      return [];
    }
    return parsed.filter(
      (item): item is CartItem =>
        typeof item === 'object' &&
        item !== null &&
        Number.isInteger(item.productId) &&
        item.productId > 0 &&
        Number.isInteger(item.quantity) &&
        item.quantity > 0 &&
        item.quantity <= MAX_CART_QUANTITY,
    );
  } catch {
    return [];
  }
}
