/** Visual identity for each service category: an icon, a tint and a one-line description. */
export interface CategoryStyle { icon: string; color: string; bg: string; blurb: string; }

const STYLES: Record<string, CategoryStyle> = {
  'home-repairs': { icon: 'handyman', color: '#c2410c', bg: '#ffedd5', blurb: 'Plumbing, electrical, carpentry and fixes' },
  cleaning: { icon: 'cleaning_services', color: '#0369a1', bg: '#e0f2fe', blurb: 'Deep cleans, kitchens, bathrooms, sofas' },
  delivery: { icon: 'local_shipping', color: '#7c3aed', bg: '#ede9fe', blurb: 'Moving help, pickups and drop-offs' },
  landscaping: { icon: 'yard', color: '#15803d', bg: '#dcfce7', blurb: 'Lawns, gardens, trimming and planting' },
  'furniture-assembly': { icon: 'chair', color: '#be185d', bg: '#fce7f3', blurb: 'Beds, wardrobes, desks and shelves' },
};

const FALLBACK: CategoryStyle[] = [
  { icon: 'home_repair_service', color: '#0f766e', bg: '#ccfbf1', blurb: 'Trusted local pros' },
  { icon: 'build', color: '#b45309', bg: '#fef3c7', blurb: 'Trusted local pros' },
  { icon: 'pest_control', color: '#4338ca', bg: '#e0e7ff', blurb: 'Trusted local pros' },
];

export function slugify(name: string): string {
  return name.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
}

/** Looks a category up by slug or by name, so job and provider records (which carry only names) match too. */
export function categoryStyle(slugOrName: string | null | undefined): CategoryStyle {
  const slug = slugify(slugOrName ?? '');
  if (STYLES[slug]) return STYLES[slug];
  let h = 0;
  for (const ch of slug) h = (h * 31 + ch.charCodeAt(0)) >>> 0;
  return FALLBACK[h % FALLBACK.length];
}
