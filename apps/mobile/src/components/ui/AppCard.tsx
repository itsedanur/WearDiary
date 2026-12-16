import React from 'react';
import { View, type StyleProp, type ViewStyle } from 'react-native';

import { useAppTheme } from '@/theme';

export type CardVariant = 'elevated' | 'outlined' | 'sand';

export interface AppCardProps {
  children: React.ReactNode;
  variant?: CardVariant;
  padded?: boolean;
  style?: StyleProp<ViewStyle>;
  testID?: string;
}

export function AppCard({
  children,
  variant = 'outlined',
  padded = true,
  style,
  testID,
}: AppCardProps): React.JSX.Element {
  const { colors, radii, shadows, spacing } = useAppTheme();

  const variantStyle: ViewStyle =
    variant === 'elevated'
      ? {
          backgroundColor: colors.surfaceElevated,
          borderColor: colors.borderSubtle,
          borderWidth: 1,
          ...shadows.subtle,
        }
      : variant === 'sand'
        ? {
            backgroundColor: colors.surface,
            borderColor: colors.borderSubtle,
            borderWidth: 1,
          }
        : {
            backgroundColor: colors.surfaceElevated,
            borderColor: colors.borderSubtle,
            borderWidth: 1,
          };

  return (
    <View
      testID={testID}
      style={[
        {
          borderRadius: radii.lg,
          padding: padded ? spacing.lg : 0,
        },
        variantStyle,
        style,
      ]}
    >
      {children}
    </View>
  );
}
