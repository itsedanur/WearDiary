import React from 'react';
import {
  ActivityIndicator,
  Pressable,
  StyleSheet,
  View,
  type StyleProp,
  type ViewStyle,
} from 'react-native';

import { AppText } from '@/components/ui/AppText';
import { useAppTheme } from '@/theme';

export type ButtonVariant = 'primary' | 'secondary' | 'outline' | 'ghost';

export interface AppButtonProps {
  label: string;
  onPress: () => void;
  variant?: ButtonVariant;
  disabled?: boolean;
  loading?: boolean;
  fullWidth?: boolean;
  accessibilityLabel?: string;
  accessibilityHint?: string;
  testID?: string;
  leftIcon?: React.ReactNode;
  style?: StyleProp<ViewStyle>;
}

export function AppButton({
  label,
  onPress,
  variant = 'primary',
  disabled = false,
  loading = false,
  fullWidth = false,
  accessibilityLabel,
  accessibilityHint,
  testID,
  leftIcon,
  style,
}: AppButtonProps): React.JSX.Element {
  const { colors, radii, spacing } = useAppTheme();
  const isDisabled = disabled || loading;

  const getContainerStyle = (pressed: boolean): ViewStyle => {
    if (isDisabled) {
      return {
        backgroundColor:
          variant === 'ghost' || variant === 'outline' ? 'transparent' : colors.disabled,
        borderColor: variant === 'outline' ? colors.disabled : 'transparent',
        borderWidth: variant === 'outline' ? 1 : 0,
      };
    }

    switch (variant) {
      case 'secondary':
        return {
          backgroundColor: pressed ? colors.borderSubtle : colors.surface,
          borderColor: colors.borderSubtle,
          borderWidth: 1,
        };
      case 'outline':
        return {
          backgroundColor: pressed ? colors.surfaceSubtle : 'transparent',
          borderColor: colors.primary,
          borderWidth: 1,
        };
      case 'ghost':
        return {
          backgroundColor: pressed ? colors.surfaceSubtle : 'transparent',
          borderWidth: 0,
        };
      case 'primary':
      default:
        return {
          backgroundColor: pressed ? colors.primaryPressed : colors.primary,
          borderWidth: 0,
        };
    }
  };

  const labelTone = isDisabled
    ? variant === 'primary'
      ? 'secondary'
      : 'secondary'
    : variant === 'primary'
      ? 'inverse'
      : 'primary';

  const spinnerColor = variant === 'primary' ? colors.textInverse : colors.textPrimary;

  return (
    <Pressable
      testID={testID}
      onPress={onPress}
      disabled={isDisabled}
      accessibilityRole="button"
      accessibilityLabel={accessibilityLabel ?? label}
      accessibilityHint={accessibilityHint}
      accessibilityState={{ disabled: isDisabled, busy: loading }}
      style={({ pressed }) => [
        styles.base,
        {
          borderRadius: radii.pill,
          paddingHorizontal: spacing.xl,
          paddingVertical: spacing.sm + 2,
          alignSelf: fullWidth ? 'stretch' : 'flex-start',
        },
        getContainerStyle(pressed),
        style,
      ]}
    >
      {loading ? (
        <ActivityIndicator size="small" color={spinnerColor} testID="app-button-spinner" />
      ) : (
        <View style={styles.contentRow}>
          {leftIcon ? <View style={{ marginRight: spacing.xs }}>{leftIcon}</View> : null}
          <AppText variant="button" tone={labelTone}>
            {label}
          </AppText>
        </View>
      )}
    </Pressable>
  );
}

const styles = StyleSheet.create({
  base: {
    minHeight: 46,
    justifyContent: 'center',
    alignItems: 'center',
  },
  contentRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
  },
});
