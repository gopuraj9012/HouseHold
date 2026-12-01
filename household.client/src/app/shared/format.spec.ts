import { budget, money } from './format';

describe('format', () => {
  it('formats rupees the Indian way', () => {
    expect(money(150000, 'INR')).toBe('₹1,50,000');
  });

  it('describes budgets', () => {
    expect(budget(1500, 3000, 'INR')).toBe('₹1,500 – ₹3,000');
    expect(budget(null, 3000, 'INR')).toBe('Up to ₹3,000');
    expect(budget(null, null, 'INR')).toBe('Open to quotes');
  });
});
