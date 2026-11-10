/**
 * TypeScript mirrors of the backend DTOs (BuyKo.Services, `*Dto` records).
 * Contract and field meaning: docs/api.md. Keep in sync whenever a DTO changes.
 */

/** CategoryDto. */
export interface Category {
  id: number;
  slug: string;
  name: string;
  imageUrl: string;
  productCount: number;
}

/** StoreDto. */
export interface Store {
  id: number;
  name: string;
  websiteUrl: string;
  logoUrl: string | null;
  /** ISO 8601, UTC. */
  lastSyncAt: string | null;
}

export type PackUnit = 'kg' | 'g' | 'l' | 'ml' | 'pcs';

/** PackSizeDto. */
export interface PackSize {
  value: number;
  unit: PackUnit;
}

/** ProductListItemDto: product card in search results and category pages. */
export interface ProductListItem {
  id: number;
  name: string;
  brand: string;
  categorySlug: string;
  imageUrl: string;
  packSize: PackSize;
  /** Lowest in-stock price, UAH; null when no store has the product in stock. */
  minPrice: number | null;
  /** Number of stores with the product in stock. */
  offersCount: number;
}

/** CategoryRefDto. */
export interface CategoryRef {
  id: number;
  slug: string;
  name: string;
}

/** OfferDto: one store's offer on the product page. */
export interface Offer {
  storeId: number;
  storeName: string;
  price: number;
  oldPrice: number | null;
  inStock: boolean;
  url: string;
  /** ISO 8601, UTC: when the price was last checked. */
  updatedAt: string;
  isBest: boolean;
}

/** ProductDetailsDto: product page. */
export interface ProductDetails {
  id: number;
  name: string;
  brand: string;
  category: CategoryRef;
  imageUrl: string;
  packSize: PackSize;
  description: string | null;
  offers: Offer[];
}

/** PagedResult&lt;T&gt;: standard list envelope. */
export interface PagedResult<T> {
  items: T[];
  page: number;
  limit: number;
  totalCount: number;
}

/** Query parameters of GET /api/v1/products. */
export interface ProductListParams {
  q?: string;
  category?: string;
  page?: number;
  limit?: number;
}
