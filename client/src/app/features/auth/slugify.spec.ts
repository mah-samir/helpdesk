import { slugify } from './register-company';

describe('slugify', () => {
  it('turns a company name into a portal address', () => {
    expect(slugify('Nile Coffee Roasters')).toBe('nile-coffee-roasters');
  });

  it('drops accents, symbols and leading or trailing dashes', () => {
    expect(slugify('  Café & Co.!  ')).toBe('cafe-co');
  });

  it('keeps addresses short', () => {
    expect(slugify('a'.repeat(60))).toHaveLength(40);
  });

  it('gives an empty address for a name with no Latin letters or digits', () => {
    expect(slugify('مقهى النيل')).toBe('');
  });
});
