import React from 'react';
import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { AppText } from '@/components/ui/AppText';
import { useAppTheme } from '@/theme';

export interface AppHeaderProps {
  eyebrow?: string;
  title: string;
  subtitle?: string;
  leftAction?: React.ReactNode;
  rightAction?: React.ReactNode;
  style?: StyleProp<ViewStyle>;
}

export function AppHeader({
  eyebrow,
  title,
  subtitle,
  leftAction,
  rightAction,
  style,
}: AppHeaderProps): React.JSX.Element {
  const { spacing } = useAppTheme();

  return (
    <View style={[{ paddingTop: spacing.sm, paddingBottom: spacing.lg }, style]}>
      <View style={styles.topRow}>
        <View style={styles.sideSlot}>{leftAction}</View>
        {eyebrow ? (
          <AppText variant="label" tone="secondary" style={styles.eyebrow}>
            {eyebrow}
          </AppText>
        ) : (
          <View />
        )}
        <View style={styles.sideSlotRight}>{rightAction}</View>
      </View>

      <AppText variant="heading1" accessibilityRole="header" style={{ marginTop: spacing.xs }}>
        {title}
      </AppText>

      {subtitle ? (
        <AppText variant="body" tone="secondary" style={{ marginTop: spacing.xs }}>
          {subtitle}
        </AppText>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  topRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    minHeight: 44,
  },
  sideSlot: {
    minWidth: 44,
    alignItems: 'flex-start',
  },
  sideSlotRight: {
    minWidth: 44,
    alignItems: 'flex-end',
  },
  eyebrow: {
    textAlign: 'center',
  },
});
