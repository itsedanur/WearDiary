import { Ionicons } from '@expo/vector-icons';
import React from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { AppButton } from '@/components/ui/AppButton';
import { AppText } from '@/components/ui/AppText';
import { useAppTheme } from '@/theme';

export interface EmptyStateProps {
  title?: string;
  message?: string;
  actionLabel?: string;
  onAction?: () => void;
  iconName?: keyof typeof Ionicons.glyphMap;
  style?: StyleProp<ViewStyle>;
}

export function EmptyState({
  title,
  message,
  actionLabel,
  onAction,
  iconName = 'sparkles-outline',
  style,
}: EmptyStateProps): React.JSX.Element {
  const { t } = useTranslation();
  const { colors, iconSizes, radii, spacing } = useAppTheme();

  return (
    <View
      testID="empty-state"
      style={[
        styles.container,
        {
          backgroundColor: colors.surfaceSubtle,
          borderRadius: radii.lg,
          borderColor: colors.borderSubtle,
          padding: spacing.xl,
        },
        style,
      ]}
    >
      <View
        style={[
          styles.iconCircle,
          { backgroundColor: colors.surface, borderRadius: radii.pill, marginBottom: spacing.md },
        ]}
      >
        <Ionicons name={iconName} size={iconSizes.md} color={colors.textSecondary} />
      </View>
      <AppText variant="heading3" align="center">
        {title ?? t('states.emptyTitle')}
      </AppText>
      <AppText variant="body" tone="secondary" align="center" style={{ marginTop: spacing.xs }}>
        {message ?? t('states.emptyMessage')}
      </AppText>
      {actionLabel && onAction ? (
        <AppButton
          label={actionLabel}
          onPress={onAction}
          variant="outline"
          style={{ marginTop: spacing.lg }}
        />
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    alignItems: 'center',
    justifyContent: 'center',
    borderWidth: 1,
  },
  iconCircle: {
    width: 48,
    height: 48,
    alignItems: 'center',
    justifyContent: 'center',
  },
});
