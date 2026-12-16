import * as Localization from 'expo-localization';

import i18n, { changeAppLanguage, detectDeviceLanguage, initializeI18n, resources } from '@/i18n';
import { formatLocalizedCurrency, formatLocalizedDate } from '@/utils/formatters';

describe('Localization & i18n', () => {
  it('provides matching keys for English and Turkish translations', () => {
    const enSections = Object.keys(resources.en.common).sort();
    const trSections = Object.keys(resources.tr.common).sort();
    expect(enSections).toEqual(trSections);
  });

  it('falls back to English for unsupported device locales and supports Turkish', () => {
    (Localization.getLocales as jest.Mock).mockReturnValueOnce([{ languageCode: 'fr' }]);
    expect(detectDeviceLanguage()).toBe('en');

    (Localization.getLocales as jest.Mock).mockReturnValueOnce([{ languageCode: 'tr' }]);
    expect(detectDeviceLanguage()).toBe('tr');
  });

  it('switches runtime language between English and Turkish', async () => {
    await initializeI18n();
    await changeAppLanguage('tr');
    expect(i18n.t('navigation.wardrobe')).toBe('Gardırop');

    await changeAppLanguage('en');
    expect(i18n.t('navigation.wardrobe')).toBe('Wardrobe');
  });

  it('formats localized dates and currencies cleanly', () => {
    const formattedDate = formatLocalizedDate('2026-12-16T12:00:00Z', 'en');
    expect(formattedDate.length).toBeGreaterThan(0);

    const formattedPrice = formatLocalizedCurrency(1250.5, 'USD', 'en');
    expect(formattedPrice).toContain('1,250.50');
  });
});
