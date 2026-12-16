import { Ionicons } from '@expo/vector-icons';
import { useQuery } from '@tanstack/react-query';
import { useRouter } from 'expo-router';
import React from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import {
  AppBadge,
  AppButton,
  AppCard,
  AppDivider,
  AppHeader,
  AppIconButton,
  AppScreen,
  AppText,
  LoadingState,
  OfflineState,
  SuccessState,
} from '@/components/ui';
import { getMobileEnv } from '@/config/env';
import { useNetworkStatus } from '@/hooks/useNetworkStatus';
import { systemService } from '@/services/systemService';
import { useAppTheme } from '@/theme';
import { formatLocalizedDate } from '@/utils/formatters';

export function HomeScreen(): React.JSX.Element {
  const { t, i18n } = useTranslation();
  const router = useRouter();
  const { colors, iconSizes, spacing } = useAppTheme();
  const network = useNetworkStatus();
  const env = getMobileEnv();

  const systemQuery = useQuery({
    queryKey: ['system-version'],
    queryFn: ({ signal }) => systemService.getVersion(signal),
    retry: false,
  });

  const formattedDate = formatLocalizedDate(new Date(), i18n.language, {
    weekday: 'long',
    month: 'long',
    day: 'numeric',
  });

  return (
    <AppScreen>
      <AppHeader
        eyebrow={formattedDate}
        title={t('home.title')}
        subtitle={t('home.subtitle')}
        rightAction={
          <AppIconButton
            icon={
              <Ionicons name="settings-outline" size={iconSizes.md} color={colors.textPrimary} />
            }
            onPress={() => router.push('/settings')}
            accessibilityLabel={t('navigation.settings')}
          />
        }
      />

      {!network.isConnected ? <OfflineState style={{ marginBottom: spacing.lg }} /> : null}

      <AppCard variant="elevated" style={{ marginBottom: spacing.lg }}>
        <View style={styles.cardHeaderRow}>
          <AppText variant="heading2">{t('home.todayCardTitle')}</AppText>
        </View>
        <AppText variant="body" tone="secondary" style={{ marginTop: spacing.xs }}>
          {t('home.todayCardBody')}
        </AppText>

        <AppDivider />

        <View style={styles.quickAccessRow}>
          <AppCard variant="sand" style={styles.quickCard}>
            <AppText variant="label" tone="secondary">
              {t('home.diaryCardMeta')}
            </AppText>
            <AppText variant="heading3" style={{ marginTop: spacing.xxs }}>
              {t('home.diaryCardTitle')}
            </AppText>
          </AppCard>

          <AppCard variant="sand" style={styles.quickCard}>
            <AppText variant="label" tone="secondary">
              {t('home.plannerCardMeta')}
            </AppText>
            <AppText variant="heading3" style={{ marginTop: spacing.xxs }}>
              {t('home.plannerCardTitle')}
            </AppText>
          </AppCard>
        </View>
      </AppCard>

      <AppCard variant="outlined" style={{ marginBottom: spacing.lg }}>
        <View style={styles.cardHeaderRow}>
          <AppText variant="heading3">{t('home.systemCardTitle')}</AppText>
          <AppBadge
            label={systemQuery.isSuccess ? t('common.online') : t('common.offline')}
            variant={systemQuery.isSuccess ? 'success' : 'neutral'}
          />
        </View>

        <View style={{ marginTop: spacing.sm }}>
          {systemQuery.isLoading ? (
            <LoadingState showSkeleton={false} message={t('home.systemConnecting')} />
          ) : systemQuery.isSuccess ? (
            <SuccessState
              title={t('home.systemConnected', {
                version: systemQuery.data.version,
                env: systemQuery.data.environment,
              })}
              message={env.apiBaseUrl}
            />
          ) : (
            <AppText variant="body" tone="secondary">
              {t('home.systemOffline')} ({env.apiBaseUrl})
            </AppText>
          )}
        </View>

        <View style={[styles.actionsColumn, { marginTop: spacing.md, gap: spacing.sm }]}>
          <AppButton
            label={t('home.checkConnection')}
            onPress={() => {
              void systemQuery.refetch();
            }}
            variant="outline"
            loading={systemQuery.isFetching}
            fullWidth
          />

          <AppButton
            label={t('home.openSettings')}
            onPress={() => router.push('/settings')}
            variant="secondary"
            fullWidth
          />

          {env.isDev ? (
            <AppButton
              label={t('home.openShowcase')}
              onPress={() => router.push('/dev/showcase')}
              variant="ghost"
              fullWidth
            />
          ) : null}
        </View>
      </AppCard>
    </AppScreen>
  );
}

const styles = StyleSheet.create({
  cardHeaderRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 8,
  },
  quickAccessRow: {
    flexDirection: 'row',
    gap: 12,
  },
  quickCard: {
    flex: 1,
  },
  actionsColumn: {
    flexDirection: 'column',
  },
});
