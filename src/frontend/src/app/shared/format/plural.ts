const pluralRules = new Intl.PluralRules('uk-UA');

/** Ukrainian word form for a count: 1 товар, 2 товари, 5 товарів, 21 товар. */
export function pluralUk(count: number, forms: { one: string; few: string; many: string }): string {
  switch (pluralRules.select(count)) {
    case 'one':
      return forms.one;
    case 'few':
      return forms.few;
    default:
      return forms.many;
  }
}
