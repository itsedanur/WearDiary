import React from 'react';
import { Pressable, StyleSheet, type StyleProp, type ViewStyle } from 'react-native';

import { useAppTheme } from '@/theme';

export type IconButtonVariant = 'subtle' | 'filled' | 'ghost';

export interface AppIconButtonProps {
  icon: React.ReactNode;
  onPress: () => void;
  accessibilityLabel: string;
  accessibilityHint?: string;
  variant?: IconButtonVariant;
  disabled?: boolean;
  testID?: string;
  style?: StyleProp<ViewStyle>;
}

export function AppIconButton({
  icon,
  onPress,
  accessibilityLabel,
  accessibilityHint,
  variant = 'subtle',
  disabled = false,
  testID,
  style,
}: AppIconButtonProps): React.JSX.Element {
  const { colors, radii } = useAppTheme();

  const backgroundColor =
    variant === 'filled' ? colors.primary : variant === 'subtle' ? colors.surface : 'transparent';

  return (
    <Pressable
      testID={testID}
      onPress={onPress}
      disabled={disabled}
      accessibilityRole="button"
      accessibilityLabel={accessibilityLabel}
      accessibilityHint={accessibilityHint}
      accessibilityState={{ disabled }}
      style={({ pressed }) => [
        styles.base,
        {
          borderRadius: radii.pill,
          backgroundColor: disabled ? colors.disabled : backgroundColor,
          opacity: pressed && !disabled ? 0.78 : 1,
        },
        style,
      ]}
    >
      {icon}
    </Pressable>
  );
}

const styles = StyleSheet.create({
  base: {
    width: 44,
    height: 44,
    alignItems: 'center',
    justifyContent: 'center',
  },
});
