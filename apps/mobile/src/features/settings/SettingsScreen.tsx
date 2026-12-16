import { AccountSettings } from './AccountSettings';
import { Ionicons } from '@expo/vector-icons';
import { useRouter } from 'expo-router';
import React from 'react';
import { useTranslation } from 'react-i18next';

import {
  AppButton,
  AppCard,
  AppDivider,
  AppHeader,
  AppIconButton,
  AppScreen,
  AppText,
} from '@/components/ui';
import { getMobileEnv } from '@/config/env';
import { useAppTheme } from '@/theme';

export function SettingsScreen(): React.JSX.Element {
  const { t } = useTranslation();
  const router = useRouter();
  const { colors, iconSizes, spacing } = useAppTheme();
  const env = getMobileEnv();

  return (
    <AppScreen scrollable keyboardAvoiding>
      <AppHeader
        title={t('settings.title')}
        subtitle={t('settings.subtitle')}
        leftAction={
          <AppIconButton
            icon={<Ionicons name="arrow-back" size={iconSizes.md} color={colors.textPrimary} />}
            onPress={() => router.back()}
            accessibilityLabel={t('common.close')}
          />
        }
      />

      <AccountSettings />
      {env.isDev && (
        <>
          <AppCard variant="sand" style={{ marginBottom: spacing.lg }}>
            <AppText variant="heading3">{t('settings.environmentSection')}</AppText>
            <AppDivider />
            <AppText variant="label" tone="secondary">
              {t('settings.environmentName')}
            </AppText>
            <AppText variant="body" style={{ marginBottom: spacing.sm }}>
              {env.appEnv}
            </AppText>
            <AppText variant="label" tone="secondary">
              {t('settings.apiBaseUrl')}
            </AppText>
            <AppText variant="body">{env.apiBaseUrl || '—'}</AppText>
          </AppCard>

          <AppCard variant="outlined">
            <AppText variant="heading3" style={{ marginBottom: spacing.sm }}>
              {t('settings.showcaseSection')}
            </AppText>
            <AppButton
              label={t('settings.openShowcase')}
              onPress={() => router.push('/dev/showcase')}
              variant="secondary"
              fullWidth
            />
          </AppCard>
        </>
      )}
    </AppScreen>
  );
}
