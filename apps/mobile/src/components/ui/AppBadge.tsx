import React from 'react';
import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { AppText, type TextTone } from '@/components/ui/AppText';
import { useAppTheme } from '@/theme';

export type BadgeVariant = 'neutral' | 'accent' | 'success' | 'warning' | 'error';

export interface AppBadgeProps {
  label: string;
  variant?: BadgeVariant;
  style?: StyleProp<ViewStyle>;
}

export function AppBadge({ label, variant = 'neutral', style }: AppBadgeProps): React.JSX.Element {
  const { colors, radii, spacing } = useAppTheme();

  const backgroundMap: Record<BadgeVariant, string> = {
    neutral: colors.surface,
    accent: colors.accent,
    success: colors.successSurface,
    warning: colors.warningSurface,
    error: colors.errorSurface,
  };

  const toneMap: Record<BadgeVariant, TextTone> = {
    neutral: 'secondary',
    accent: 'primary', // Espresso (#292521) on Taupe (#B29B87) passes WCAG AA (~5.6:1)
    success: 'success',
    warning: 'warning',
    error: 'error',
  };

  return (
    <View
      style={[
        styles.badge,
        {
          backgroundColor: backgroundMap[variant],
          borderRadius: radii.pill,
          paddingHorizontal: spacing.sm,
          paddingVertical: spacing.xxs + 1,
        },
        style,
      ]}
    >
      <AppText variant="label" tone={toneMap[variant]} style={styles.text}>
        {label}
      </AppText>
    </View>
  );
}

const styles = StyleSheet.create({
  badge: {
    alignSelf: 'flex-start',
  },
  text: {
    fontSize: 10,
    lineHeight: 14,
  },
});
