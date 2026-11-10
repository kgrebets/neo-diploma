import { UahPipe } from './uah.pipe';

/** Intl uses non-breaking spaces; normalize them to plain spaces for readable assertions. */
const plain = (text: string) => text.replace(/\s/g, ' ');

describe('UahPipe', () => {
  const pipe = new UahPipe();

  it('formats with Ukrainian digit grouping and the hryvnia sign', () => {
    expect(plain(pipe.transform(1489))).toBe('1 489 ₴');
  });

  it('keeps kopecks when present', () => {
    expect(plain(pipe.transform(59.5))).toBe('59,5 ₴');
  });

  it('returns an empty string for a missing price', () => {
    expect(pipe.transform(null)).toBe('');
  });
});
