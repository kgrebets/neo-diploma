/**
 * A real product photo (`/images/{categoryId}/{productId}.webp`, uploaded by the ingest worker) rather than the
 * category placeholder (`/images/categories/{slug}.svg`) the API sends when a product has no photo yet.
 */
export function isProductPhoto(imageUrl: string | null | undefined): boolean {
  return imageUrl != null && /^\/images\/\d+\//.test(imageUrl);
}
