import { percentChange } from './percent';

describe('percentChange', () => {
  it('shows how much dearer, with one decimal and a Ukrainian comma', () => {
    expect(percentChange(1254, 1177)).toBe('+6,5%');
  });

  it('shows how much cheaper with a minus sign', () => {
    expect(percentChange(1100, 1177)).toBe('−6,5%');
  });

  it('drops a zero decimal', () => {
    expect(percentChange(1500, 1000)).toBe('+50%');
  });

  it('is empty when there is nothing to compare or the difference rounds to zero', () => {
    expect(percentChange(1177, 1177)).toBe('');
    expect(percentChange(1177.2, 1177)).toBe('');
    expect(percentChange(100, 0)).toBe('');
  });
});
