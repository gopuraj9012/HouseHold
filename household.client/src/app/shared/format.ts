export function money(amount: number | null | undefined, currency: string): string {
  if (amount === null || amount === undefined) return '';
  try {
    return new Intl.NumberFormat(currency === 'INR' ? 'en-IN' : undefined, {
      style: 'currency', currency, maximumFractionDigits: 0,
    }).format(amount);
  } catch {
    return `${currency} ${amount}`;
  }
}

export function budget(min: number | null, max: number | null, currency: string): string {
  if (min && max) return `${money(min, currency)} – ${money(max, currency)}`;
  if (max) return `Up to ${money(max, currency)}`;
  if (min) return `From ${money(min, currency)}`;
  return 'Open to quotes';
}

export const STATUS_LABEL: Record<string, string> = {
  Open: 'Open for quotes', Booked: 'Booked', InProgress: 'In progress', Completed: 'Completed', Cancelled: 'Cancelled',
  Sent: 'Waiting', Accepted: 'Accepted', Declined: 'Not chosen', Withdrawn: 'Withdrawn',
};
