import AsyncStorage from '@react-native-async-storage/async-storage';
import * as Localization from 'expo-localization';
import i18n, { changeLanguage as i18nChangeLanguage, use as i18nUse } from 'i18next';
import { initReactI18next } from 'react-i18next';

import enCommon from '@/i18n/en/common.json';
import trCommon from '@/i18n/tr/common.json';
import { useAppPreferencesStore, type SupportedLocale } from '@/store/appPreferencesStore';

const LANGUAGE_STORAGE_KEY = 'weardiary.ui.language';

export const resources = {
  en: { common: enCommon },
  tr: { common: trCommon },
} as const;

export function detectDeviceLanguage(): SupportedLocale {
  try {
    const locales = Localization.getLocales();
    const primary = locales[0]?.languageCode?.toLowerCase();
    if (primary === 'tr') {
      return 'tr';
    }
  } catch {
    // Fallback cleanly to English in headless or test environments
  }
  return 'en';
}

export async function initializeI18n(): Promise<SupportedLocale> {
  let initialLanguage: SupportedLocale = detectDeviceLanguage();

  try {
    const stored = await AsyncStorage.getItem(LANGUAGE_STORAGE_KEY);
    if (stored === 'en' || stored === 'tr') {
      initialLanguage = stored;
    }
  } catch {
    // Ignore storage read issues and proceed with device language
  }

  if (!i18n.isInitialized) {
    await i18nUse(initReactI18next).init({
      resources,
      lng: initialLanguage,
      fallbackLng: 'en',
      defaultNS: 'common',
      ns: ['common'],
      interpolation: {
        escapeValue: false,
      },
    });
  } else if (i18n.language !== initialLanguage) {
    await i18nChangeLanguage(initialLanguage);
  }

  useAppPreferencesStore.getState().setPreferredLocale(initialLanguage);
  return initialLanguage;
}

export async function changeAppLanguage(locale: SupportedLocale): Promise<void> {
  await i18nChangeLanguage(locale);
  useAppPreferencesStore.getState().setPreferredLocale(locale);
  try {
    await AsyncStorage.setItem(LANGUAGE_STORAGE_KEY, locale);
  } catch {
    // Keep runtime language switch functional even if persistence fails
  }
}

export default i18n;
