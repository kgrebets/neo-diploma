import { pluralUk } from './plural';

describe('pluralUk', () => {
  const forms = { one: 'товар', few: 'товари', many: 'товарів' };

  it.each([
    [0, 'товарів'],
    [1, 'товар'],
    [2, 'товари'],
    [4, 'товари'],
    [5, 'товарів'],
    [11, 'товарів'],
    [12, 'товарів'],
    [21, 'товар'],
    [22, 'товари'],
    [25, 'товарів'],
  ])('%i → %s', (count, expected) => {
    expect(pluralUk(count, forms)).toBe(expected);
  });
});
