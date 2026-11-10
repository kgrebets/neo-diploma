/** Tile backgrounds from the design, one per category in display order. Presentation only, not part of the API. */
const CATEGORY_COLORS = ['#E3F2E8', '#FFEEDB', '#FFF4D4', '#E5EEF8', '#EFEAF9', '#FCE9E6', '#E1F3F1', '#EDF3E3'];

/** Background for the category at `index` (0-based display position); repeats after eight. */
export function categoryColor(index: number): string {
  return CATEGORY_COLORS[((index % CATEGORY_COLORS.length) + CATEGORY_COLORS.length) % CATEGORY_COLORS.length];
}
