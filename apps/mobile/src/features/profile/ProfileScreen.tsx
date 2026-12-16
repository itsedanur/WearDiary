import { Photo } from './Preferences';
import { useProfile } from './profileApi';
import { useRouter } from 'expo-router';
import React from 'react';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { LoadingState, AppButton, AppCard, AppHeader, AppScreen, AppText } from '@/components/ui';
import { getMobileEnv } from '@/config/env';
import { useAppTheme } from '@/theme';

export function ProfileScreen(): React.JSX.Element {
  const { t, i18n } = useTranslation();
  const router = useRouter();
  const { spacing } = useAppTheme();
  const { data, error, refetch } = useProfile();
  const env = getMobileEnv();

  return (
    <AppScreen scrollable>
      <AppHeader title={t('profile.title')} />
      {error ? (
        <AppButton label={t('account.retry')} onPress={() => void refetch()} />
      ) : !data ? (
        <LoadingState />
      ) : (
        <AppCard variant="sand" style={{ marginBottom: spacing.lg }}>
          <Photo />
          <AppText variant="heading2">{data.displayName}</AppText>
          <AppText tone="secondary">@{data.username}</AppText>
          {!!data.bio && <AppText>{data.bio}</AppText>}
          {!!data.city && <AppText>{data.city}</AppText>}
          <AppText variant="caption">
            {t('account.joined', {
              date: new Intl.DateTimeFormat(i18n.language, {
                timeZone: data.settings.timezoneId,
                dateStyle: 'medium',
              }).format(new Date(data.createdAtUtc)),
            })}
          </AppText>
        </AppCard>
      )}
      <View style={{ gap: spacing.sm }}>
        <AppButton
          label={t('profile.openSettings')}
          onPress={() => router.push('/settings')}
          variant="primary"
          fullWidth
        />
        {env.isDev ? (
          <AppButton
            label={t('profile.openShowcase')}
            onPress={() => router.push('/dev/showcase')}
            variant="outline"
            fullWidth
          />
        ) : null}
      </View>
    </AppScreen>
  );
}
