import { computed, Service, signal } from '@angular/core';
import { CartStrategy } from '../models/api.models';

/** A cart line: only what and how many. Prices are always computed by the server at request time. */
export interface CartItem {
  productId: number;
  quantity: number;
}

export const CART_STORAGE_KEY = 'buyko.cart.v1';
export const CART_STRATEGY_STORAGE_KEY = 'buyko.cart.strategy';
export const MAX_CART_QUANTITY = 99;

/** Different products in one cart: the API optimizes and saves up to 50 (docs/api.md). */
export const MAX_CART_LINES = 50;

/**
 * Guest cart kept in localStorage (docs/architecture.md), plus the purchase plan the user picked.
 * Signed-in users can also keep snapshots of it on the server (SavedCartsApi).
 */
@Service()
export class CartStore {
  private readonly items = signal<CartItem[]>(readStoredCart());
  private readonly selectedStrategy = signal<CartStrategy>(readStoredStrategy());

  readonly lines = this.items.asReadonly();

  /** Purchase plan shown on the cart page: minimum total price or minimum number of stores. */
  readonly strategy = this.selectedStrategy.asReadonly();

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

  /** Empties the cart and returns what was in it (e.g. for "undo"). */
  clear(): CartItem[] {
    const previous = this.items();
    this.save([]);
    return previous;
  }

  /**
   * Adds other lines to the cart (e.g. a saved cart): quantities of the same product add up, up to the maximum.
   * New products beyond {@link MAX_CART_LINES} are not added; returns how many were left out.
   */
  merge(items: readonly CartItem[]): number {
    const merged = this.items().map((item) => ({ ...item }));
    let leftOut = 0;
    for (const { productId, quantity } of items) {
      const existing = merged.find((item) => item.productId === productId);
      if (existing) {
        existing.quantity = Math.min(existing.quantity + quantity, MAX_CART_QUANTITY);
      } else if (merged.length < MAX_CART_LINES) {
        merged.push({ productId, quantity: Math.min(quantity, MAX_CART_QUANTITY) });
      } else {
        leftOut++;
      }
    }
    this.save(merged);
    return leftOut;
  }

  /** Replaces the whole cart, e.g. to undo clearing it. */
  replace(items: CartItem[]): void {
    this.save(items.map((item) => ({ ...item })));
  }

  selectStrategy(strategy: CartStrategy): void {
    this.selectedStrategy.set(strategy);
    try {
      localStorage.setItem(CART_STRATEGY_STORAGE_KEY, strategy);
    } catch {
      // Not critical: the choice simply is not remembered.
    }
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

function readStoredStrategy(): CartStrategy {
  try {
    return localStorage.getItem(CART_STRATEGY_STORAGE_KEY) === 'minStores' ? 'minStores' : 'minTotalPrice';
  } catch {
    return 'minTotalPrice';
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
