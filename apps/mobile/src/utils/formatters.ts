import type { SupportedLocale } from '@/store/appPreferencesStore';

function toIntlLocale(locale: SupportedLocale | string): string {
  return locale.startsWith('tr') ? 'tr-TR' : 'en-US';
}

export function formatLocalizedDate(
  value: Date | string,
  locale: SupportedLocale | string,
  options: Intl.DateTimeFormatOptions = { year: 'numeric', month: 'short', day: 'numeric' },
): string {
  const date = typeof value === 'string' ? new Date(value) : value;
  if (Number.isNaN(date.getTime())) {
    return '';
  }
  return new Intl.DateTimeFormat(toIntlLocale(locale), options).format(date);
}

export function formatLocalizedNumber(
  value: number,
  locale: SupportedLocale | string,
  options?: Intl.NumberFormatOptions,
): string {
  return new Intl.NumberFormat(toIntlLocale(locale), options).format(value);
}

export function formatLocalizedCurrency(
  amount: number,
  currencyCode: string,
  locale: SupportedLocale | string,
): string {
  return new Intl.NumberFormat(toIntlLocale(locale), {
    style: 'currency',
    currency: currencyCode,
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(amount);
}
