import { isProductPhoto } from './product-photo';

describe('isProductPhoto', () => {
  it('tells an uploaded photo from the category placeholder', () => {
    expect(isProductPhoto('/images/1/1935.webp')).toBe(true);
    expect(isProductPhoto('/images/categories/cat-food.svg')).toBe(false);
    expect(isProductPhoto('https://store.example/images/1/2.jpg')).toBe(false);
    expect(isProductPhoto(null)).toBe(false);
  });
});
