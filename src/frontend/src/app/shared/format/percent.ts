const formatter = new Intl.NumberFormat('uk-UA', { maximumFractionDigits: 1 });

/**
 * How much `value` differs from `base`, in percent with a sign: (1254, 1177) → "+6,5%" (dearer), (1100, 1177) → "−6,5%"
 * (cheaper, with a real minus sign). Empty when there is no base or the difference rounds to 0%.
 */
export function percentChange(value: number, base: number): string {
  if (!(base > 0)) {
    return '';
  }

  const percent = ((value - base) / base) * 100;
  const rounded = Math.round(Math.abs(percent) * 10) / 10;
  if (rounded === 0) {
    return '';
  }

  return `${percent > 0 ? '+' : '−'}${formatter.format(rounded)}%`;
}
