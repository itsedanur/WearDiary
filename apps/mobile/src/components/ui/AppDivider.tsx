import React from 'react';
import { View, type StyleProp, type ViewStyle } from 'react-native';

import { useAppTheme } from '@/theme';

export interface AppDividerProps {
  spacingVertical?: number;
  style?: StyleProp<ViewStyle>;
}

export function AppDivider({ spacingVertical, style }: AppDividerProps): React.JSX.Element {
  const { colors, spacing } = useAppTheme();

  return (
    <View
      accessibilityRole="none"
      style={[
        {
          height: 1,
          backgroundColor: colors.borderSubtle,
          marginVertical: spacingVertical ?? spacing.md,
        },
        style,
      ]}
    />
  );
}
