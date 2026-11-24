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
  /** Price per base unit of the product (`ProductDetails.unitPriceBase`). */
  unitPrice: number;
  oldPrice: number | null;
  inStock: boolean;
  url: string;
  /** ISO 8601, UTC: when the price was last checked. */
  updatedAt: string;
  isBest: boolean;
}

export type UnitPriceBase = 'kg' | 'l' | 'pcs';

/** ProductAttributeDto: a characteristic, e.g. «Тип корму: Сухий». */
export interface ProductAttribute {
  name: string;
  value: string;
}

/** ProductVariantDto: another pack size of the same product line (the current one included). */
export interface ProductVariant {
  id: number;
  packSize: PackSize;
  minPrice: number | null;
  isCurrent: boolean;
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
  /** Lowest / highest in-stock price; null when no store has it in stock. */
  minPrice: number | null;
  maxPrice: number | null;
  unitPriceBase: UnitPriceBase;
  attributes: ProductAttribute[];
  /** Pack sizes of the line, smallest first; empty when there are no variants. */
  variants: ProductVariant[];
  /** In stock first, cheapest first. */
  offers: Offer[];
}

/** PagedResult&lt;T&gt;: standard list envelope. */
export interface PagedResult<T> {
  items: T[];
  page: number;
  limit: number;
  totalCount: number;
}

/** POST /api/v1/optimize body line (CartLine). */
export interface CartLine {
  productId: number;
  quantity: number;
}

export type CartStrategy = 'minTotalPrice' | 'minStores';

/** CartOfferDto: one store's offer for a cart item. */
export interface CartOffer {
  storeId: number;
  storeName: string;
  price: number;
  inStock: boolean;
  url: string;
}

/** CartItemDto: a product of the cart that can be bought. */
export interface CartItemInfo {
  productId: number;
  name: string;
  categoryName: string;
  imageUrl: string;
  packSize: PackSize;
  quantity: number;
  offers: CartOffer[];
}

/** CartPlanLineDto. */
export interface CartPlanLine {
  productId: number;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
  /** The product page in this store. */
  url: string;
}

/** CartStoreGroupDto: what to buy in one store. */
export interface CartStoreGroup {
  storeId: number;
  storeName: string;
  websiteUrl: string;
  subtotal: number;
  units: number;
  lines: CartPlanLine[];
}

/** CartPlanDto: one purchase plan; groups are sorted by subtotal, largest first. */
export interface CartPlan {
  strategy: CartStrategy;
  total: number;
  storesCount: number;
  stores: CartStoreGroup[];
}

/** UnavailableCartItemDto. */
export interface UnavailableCartItem {
  productId: number;
  name: string | null;
  imageUrl: string | null;
  quantity: number;
  reason: 'noOffers' | 'notFound';
}

/** CartOptimizationDto: response of POST /api/v1/optimize. */
export interface CartOptimization {
  currency: string;
  items: CartItemInfo[];
  plans: CartPlan[];
  /** Cost at the highest in-stock prices (baseline for savings). */
  maxTotal: number;
  bestSingleStoreTotal: number | null;
  unavailable: UnavailableCartItem[];
}

/** CategorySuggestionDto. */
export interface CategorySuggestion {
  id: number;
  slug: string;
  name: string;
}

/** ProductSuggestionDto. */
export interface ProductSuggestion {
  id: number;
  name: string;
  brand: string;
  imageUrl: string;
  minPrice: number | null;
}

/** SuggestionsDto: GET /api/v1/autocomplete. */
export interface Suggestions {
  categories: CategorySuggestion[];
  products: ProductSuggestion[];
}

/** UserDto: the signed-in user. */
export interface User {
  id: number;
  email: string;
  name: string;
}

/** POST /api/v1/auth/login body. */
export interface LoginRequest {
  email: string;
  password: string;
}

/** POST /api/v1/auth/register body. */
export interface RegisterRequest {
  email: string;
  password: string;
  name: string;
}

/** Query parameters of GET /api/v1/products. */
export interface ProductListParams {
  q?: string;
  category?: string;
  page?: number;
  limit?: number;
}

/** SavedCartDto: GET/POST /api/v1/saved-carts. No name (the UI shows `createdAt`) and no prices. */
export interface SavedCart {
  id: number;
  /** ISO 8601, UTC. */
  createdAt: string;
  /** By product name; products removed from the catalog are gone. */
  items: SavedCartItem[];
}

export interface SavedCartItem {
  productId: number;
  name: string;
  /** Product photo, or the category picture while there is none. */
  imageUrl: string;
  quantity: number;
}
