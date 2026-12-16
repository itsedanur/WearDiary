import React from 'react';
import { useTranslation } from 'react-i18next';
import { ActivityIndicator, StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { AppText } from '@/components/ui/AppText';
import { Skeleton } from '@/components/ui/Skeleton';
import { useAppTheme } from '@/theme';

export interface LoadingStateProps {
  title?: string;
  message?: string;
  showSkeleton?: boolean;
  style?: StyleProp<ViewStyle>;
}

export function LoadingState({
  title,
  message,
  showSkeleton = true,
  style,
}: LoadingStateProps): React.JSX.Element {
  const { t } = useTranslation();
  const { colors, spacing } = useAppTheme();

  return (
    <View style={[styles.container, { paddingVertical: spacing.xl }, style]} testID="loading-state">
      <ActivityIndicator size="small" color={colors.primary} />
      <AppText variant="heading3" align="center" style={{ marginTop: spacing.md }}>
        {title ?? t('states.loadingTitle')}
      </AppText>
      <AppText variant="body" tone="secondary" align="center" style={{ marginTop: spacing.xxs }}>
        {message ?? t('states.loadingMessage')}
      </AppText>

      {showSkeleton ? (
        <View style={[styles.skeletonGroup, { marginTop: spacing.lg, gap: spacing.sm }]}>
          <Skeleton height={84} borderRadius={14} />
          <Skeleton width="72%" height={16} />
          <Skeleton width="48%" height={14} />
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    alignItems: 'center',
    justifyContent: 'center',
  },
  skeletonGroup: {
    width: '100%',
  },
});
